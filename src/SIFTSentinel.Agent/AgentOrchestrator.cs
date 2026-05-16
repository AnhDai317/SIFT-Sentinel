using System.Text;
using System.Text.Json;
using SIFTSentinel.Agent.Models;
using SIFTSentinel.Logging;
using SIFTSentinel.Logging.Models;
using SIFTSentinel.MCP.Handlers;
using SIFTSentinel.MCP.Models;
using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.Agent;

public class AgentOrchestrator
{
    private readonly HttpClient _httpClient;
    private readonly McpRequestHandler _mcpHandler;
    private readonly SelfCorrectionLoop _selfCorrection;
    private readonly AuditLogger _auditLogger;
    private readonly string _apiKey;
    private readonly int _maxIterations;

    private static readonly string SystemPrompt =
        File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Prompts", "SystemPrompt.md"));

    public AgentOrchestrator(
        HttpClient httpClient,
        McpRequestHandler mcpHandler,
        SelfCorrectionLoop selfCorrection,
        AuditLogger auditLogger,
        string apiKey,
        int maxIterations = 5)
    {
        _httpClient = httpClient;
        _mcpHandler = mcpHandler;
        _selfCorrection = selfCorrection;
        _auditLogger = auditLogger;
        _apiKey = apiKey;
        _maxIterations = maxIterations;
    }

    public async Task<Investigation> RunInvestigationAsync(EvidenceFile evidence)
    {
        var investigation = new Investigation
        {
            EvidenceFile = evidence,
            Status = InvestigationStatus.Running
        };

        await _auditLogger.LogAsync(new AuditEvent
        {
            InvestigationId = investigation.Id,
            EventType = AuditEventType.InvestigationStarted,
            Description = $"Investigation started for: {evidence.FileName} ({evidence.Type})"
        });

        // Groq dung OpenAI format — system prompt nam trong messages list
        var messages = new List<GroqMessage>
        {
            new() { Role = "system", Content = SystemPrompt },
            new() { Role = "user",   Content = BuildInitialPrompt(evidence) }
        };

        for (int iteration = 0; iteration < _maxIterations; iteration++)
        {
            investigation.CurrentIteration = iteration;
            var iterLog = new IterationLog { IterationNumber = iteration };
            investigation.IterationLogs.Add(iterLog);

            var aiResponse = await CallGroqAsync(messages);
            iterLog.ClaudeReasoning = aiResponse.Reasoning;

            await _auditLogger.LogAsync(new AuditEvent
            {
                InvestigationId = investigation.Id,
                Iteration = iteration,
                EventType = AuditEventType.AiReasoning,
                Description = aiResponse.Reasoning,
                TokensUsed = aiResponse.TokensUsed
            });

            if (aiResponse.ToolRequest != null)
            {
                iterLog.ToolRequested = aiResponse.ToolRequest.ToolName;
                aiResponse.ToolRequest.InvestigationId = investigation.Id;
                aiResponse.ToolRequest.Iteration = iteration;

                var toolResponse = await _mcpHandler.HandleAsync(aiResponse.ToolRequest);
                iterLog.ToolResult = toolResponse;

                messages.Add(new GroqMessage { Role = "assistant", Content = aiResponse.RawResponse });
                messages.Add(new GroqMessage
                {
                    Role = "user",
                    Content = $"Tool result from {aiResponse.ToolRequest.ToolName}:\n" +
                               $"{JsonSerializer.Serialize(toolResponse)}\n\nContinue your analysis."
                });
            }

            foreach (var finding in aiResponse.NewFindings)
            {
                finding.DiscoveredAtIteration = iteration;
                var validation = await _selfCorrection.ValidateFindingAsync(finding, investigation, iteration);

                if (validation.IsValid)
                {
                    investigation.Findings.Add(finding);
                    await _auditLogger.LogAsync(new AuditEvent
                    {
                        InvestigationId = investigation.Id,
                        Iteration = iteration,
                        EventType = finding.IsConfirmed ? AuditEventType.FindingConfirmed : AuditEventType.FindingInferred,
                        Description = $"[{finding.Severity}] {finding.Title}: {finding.Description}"
                    });
                }
                else
                {
                    await _auditLogger.LogAsync(new AuditEvent
                    {
                        InvestigationId = investigation.Id,
                        Iteration = iteration,
                        EventType = AuditEventType.HallucinationDetected,
                        Description = $"Finding rejected: {finding.Title}. Reason: {validation.RejectionReason}"
                    });
                }
            }

            if (aiResponse.IsComplete)
            {
                investigation.Status = InvestigationStatus.Completed;
                break;
            }

            if (iteration == _maxIterations - 1)
            {
                investigation.Status = InvestigationStatus.CompletedWithWarning;
                investigation.Warning = $"Reached max iterations ({_maxIterations}).";
            }
        }

        await _auditLogger.LogAsync(new AuditEvent
        {
            InvestigationId = investigation.Id,
            EventType = AuditEventType.InvestigationCompleted,
            Description = $"Done. {investigation.Findings.Count} findings. Status: {investigation.Status}"
        });

        return investigation;
    }

    private async Task<AiResponse> CallGroqAsync(List<GroqMessage> messages)
    {
        var requestBody = new
        {
            model = "llama-3.3-70b-versatile",
            max_tokens = 2048,
            temperature = 0.1,
            messages = messages.Select(m => new { role = m.Role, content = m.Content })
        };

        // Groq dung Bearer token — KHAC voi Anthropic x-api-key
        var request = new HttpRequestMessage(HttpMethod.Post,
            "https://api.groq.com/openai/v1/chat/completions");
        request.Headers.Add("Authorization", $"Bearer {_apiKey}");
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Console.Error.WriteLine($"[Groq] Error {response.StatusCode}: {json}");
            return new AiResponse { Reasoning = $"API error: {response.StatusCode}" };
        }

        return ParseGroqResponse(json);
    }

    private AiResponse ParseGroqResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);

        // Groq/OpenAI: choices[0].message.content
        // Anthropic:   content[0].text   <-- KHAC NHAU
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        var tokensUsed = doc.RootElement
            .TryGetProperty("usage", out var usage)
            ? usage.GetProperty("completion_tokens").GetInt32()
            : 0;

        var result = new AiResponse { RawResponse = content, TokensUsed = tokensUsed };

        if (content.Contains("TOOL_REQUEST:"))
        {
            var toolJson = ExtractAfter(content, "TOOL_REQUEST:").Split('\n')[0].Trim();
            try
            {
                result.ToolRequest = JsonSerializer.Deserialize<McpRequest>(toolJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[Parse] TOOL_REQUEST failed: {ex.Message}");
            }
        }

        if (content.Contains("FINDING:"))
        {
            var findingJson = ExtractAfter(content, "FINDING:").Split('\n')[0].Trim();
            try
            {
                var finding = JsonSerializer.Deserialize<Finding>(findingJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (finding != null) result.NewFindings.Add(finding);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[Parse] FINDING failed: {ex.Message}");
            }
        }

        result.IsComplete = content.Contains("INVESTIGATION_COMPLETE");
        result.Reasoning = content.Split("TOOL_REQUEST:")[0].Split("FINDING:")[0].Trim();

        return result;
    }

 private string BuildInitialPrompt(EvidenceFile evidence) =>
        $$"""
        You are analyzing the following evidence file:

        File: {{{evidence.FileName}}}
        Type: {{{evidence.Type}}}
        Path: {{{evidence.FullPath}}}
        Size: {{{evidence.SizeBytes:N0}}} bytes
        Ingested: {{{evidence.IngestedAt:O}}}
        Evidence Integrity: {{{(evidence.IsIntact ? "VERIFIED" : "COMPROMISED - DO NOT PROCEED")}}}

        Available tools:
        - MFTTimeline: Analyze Master File Table for file system timeline
        - Amcache: Check recently executed programs (even deleted ones)
        - Prefetch: Analyze execution history from Prefetch files
        - Registry: Examine Registry for persistence mechanisms

        For each tool call respond with exactly one line:
        TOOL_REQUEST: {"toolName": "...", "evidencePath": "...", "reasoning": "..."}

        For each finding respond with exactly one line:
        FINDING: {"title": "...", "description": "...", "severity": "Critical|High|Medium|Low|Info", "isConfirmed": true|false}

        When done:
        INVESTIGATION_COMPLETE
        """;

    private static string ExtractAfter(string text, string marker)
    {
        var idx = text.IndexOf(marker, StringComparison.Ordinal);
        return idx < 0 ? string.Empty : text[(idx + marker.Length)..].TrimStart();
    }
}

internal class GroqMessage
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

internal class AiResponse
{
    public string RawResponse { get; set; } = string.Empty;
    public string Reasoning { get; set; } = string.Empty;
    public McpRequest? ToolRequest { get; set; }
    public List<Finding> NewFindings { get; set; } = new();
    public bool IsComplete { get; set; }
    public int TokensUsed { get; set; }
}