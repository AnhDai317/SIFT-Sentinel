using SIFTSentinel.Logging;
using SIFTSentinel.Logging.Models;
using SIFTSentinel.MCP.Models;
using SIFTSentinel.MCP.Tools;
using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.MCP.Handlers;

/// <summary>
/// Trung tâm điều phối của MCP Server.
/// 
/// LUỒNG HOẠT ĐỘNG:
/// Claude gửi McpRequest → Handler validate → Route đến đúng Tool → Log mọi thứ → Trả McpResponse
/// 
/// Handler KHÔNG bao giờ cho phép:
/// - Path ngoài /cases/
/// - Tool không có trong danh sách whitelist
/// - Request thiếu reasoning (để đảm bảo Audit Trail có ý nghĩa)
/// </summary>
public class McpRequestHandler
{
    private readonly Dictionary<string, IMcpTool> _tools;
    private readonly AuditLogger _auditLogger;

    public McpRequestHandler(IEnumerable<IMcpTool> tools, AuditLogger auditLogger)
    {
        // Chỉ các tool trong danh sách này mới được phép gọi
        // Đây là whitelist — không phải blacklist
        _tools = tools.ToDictionary(t => t.ToolName, StringComparer.OrdinalIgnoreCase);
        _auditLogger = auditLogger;
    }

    public async Task<McpResponse> HandleAsync(McpRequest request)
    {
        var startTime = DateTime.UtcNow;

        // VALIDATE 1: Reasoning bắt buộc — không có reasoning = không chạy
        if (string.IsNullOrWhiteSpace(request.Reasoning))
        {
            return ErrorResponse("Request must include reasoning. Why do you need to run this tool?");
        }

        // VALIDATE 2: Tool phải có trong whitelist
        if (!_tools.TryGetValue(request.ToolName, out var tool))
        {
            await _auditLogger.LogAsync(new AuditEvent
            {
                InvestigationId = request.InvestigationId,
                Iteration = request.Iteration,
                EventType = AuditEventType.ToolCalled,
                Description = $"BLOCKED: Unknown tool '{request.ToolName}' requested. " +
                               $"Reason given: {request.Reasoning}",
                Labels = new Dictionary<string, string> { ["blocked"] = "true" }
            });

            return ErrorResponse($"Tool '{request.ToolName}' not found. " +
                                  $"Available tools: {string.Join(", ", _tools.Keys)}");
        }

        // VALIDATE 3: Path phải bắt đầu bằng /cases/
        if (!request.EvidencePath.StartsWith("/cases/", StringComparison.OrdinalIgnoreCase))
        {
            await _auditLogger.LogAsync(new AuditEvent
            {
                InvestigationId = request.InvestigationId,
                Iteration = request.Iteration,
                EventType = AuditEventType.EvidenceIntegrityCheck,
                Description = $"SECURITY VIOLATION: Attempted to access path outside /cases/: {request.EvidencePath}",
                Labels = new Dictionary<string, string> { ["security_violation"] = "true" }
            });

            return ErrorResponse($"Security violation: Path must be under /cases/. Got: {request.EvidencePath}");
        }

        // LOG: Bắt đầu gọi tool
        await _auditLogger.LogToolCalledAsync(
            request.InvestigationId,
            request.Iteration,
            request.ToolName,
            $"Reason: {request.Reasoning} | Path: {request.EvidencePath}"
        );

        // CHẠY TOOL
        ToolResult toolResult;
        try
        {
            toolResult = await tool.ExecuteAsync(request.EvidencePath, request.Options);
        }
        catch (Exception ex)
        {
            await _auditLogger.LogAsync(new AuditEvent
            {
                InvestigationId = request.InvestigationId,
                Iteration = request.Iteration,
                EventType = AuditEventType.ToolCompleted,
                ToolName = request.ToolName,
                Description = $"Tool crashed: {ex.Message}",
                Labels = new Dictionary<string, string> { ["error"] = "true" }
            });

            return ErrorResponse($"Tool execution failed: {ex.Message}");
        }

        var executionMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;

        // LOG: Tool hoàn thành
        await _auditLogger.LogAsync(new AuditEvent
        {
            InvestigationId = request.InvestigationId,
            Iteration = request.Iteration,
            EventType = AuditEventType.ToolCompleted,
            ToolName = request.ToolName,
            Description = toolResult.Summary,
            DurationMs = executionMs,
            Labels = new Dictionary<string, string>
            {
                ["success"] = toolResult.Success.ToString(),
                ["record_count"] = toolResult.RecordCount.ToString(),
                ["suspicious_count"] = toolResult.SuspiciousFindings.Count.ToString()
            }
        });

        // BUILD RESPONSE
        return new McpResponse
        {
            Success = toolResult.Success,
            Summary = toolResult.Summary,
            Data = toolResult.ParsedData,
            ExecutionMs = executionMs,
            ErrorMessage = toolResult.ErrorMessage,
            SuspiciousItems = toolResult.SuspiciousFindings.Select(f => new SuspiciousItem
            {
                Name = f.Name,
                Description = f.Description,
                Severity = f.Severity.ToString(),
                TraceReference = $"InvestigationId={request.InvestigationId}, Tool={request.ToolName}, Iteration={request.Iteration}"
            }).ToList(),
            SuggestedNextSteps = BuildSuggestedNextSteps(toolResult)
        };
    }

    /// <summary>
    /// Gợi ý bước tiếp theo dựa trên kết quả tool vừa chạy.
    /// Claude có thể dùng gợi ý này để tự quyết định chạy tool nào tiếp theo.
    /// </summary>
    private List<string> BuildSuggestedNextSteps(ToolResult result)
    {
        var steps = new List<string>();

        if (result.SuspiciousFindings.Any(f => f.Severity >= SeverityLevel.High))
        {
            steps.Add("High severity artifacts found. Run AmcacheTool to verify if these executables were recently run.");
            steps.Add("Run PrefetchTool to check execution history of suspicious files.");
        }

        if (result.SuspiciousFindings.Any(f => f.Description.Contains("deleted")))
        {
            steps.Add("Deleted files detected. Consider running RegistryTool to check for persistence mechanisms.");
        }

        if (!result.SuspiciousFindings.Any())
        {
            steps.Add("No suspicious artifacts in MFT. Consider checking memory dump if available.");
        }

        return steps;
    }

    private static McpResponse ErrorResponse(string message) => new()
    {
        Success = false,
        ErrorMessage = message,
        Summary = $"Error: {message}"
    };
}