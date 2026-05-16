using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SIFTSentinel.Agent;
using SIFTSentinel.API.Hubs;
using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvestigationController : ControllerBase
{
    private readonly AgentOrchestrator _orchestrator;
    private readonly IHubContext<SentinelHub> _hub;
    private readonly ILogger<InvestigationController> _logger;

    // In-memory store — đủ dùng cho hackathon
    private static readonly Dictionary<Guid, Agent.Models.Investigation> _investigations = new();

    public InvestigationController(
        AgentOrchestrator orchestrator,
        IHubContext<SentinelHub> hub,
        ILogger<InvestigationController> logger)
    {
        _orchestrator = orchestrator;
        _hub = hub;
        _logger = logger;
    }

    /// <summary>
    /// POST /api/investigation/start
    /// User submit evidence file → bắt đầu investigation
    /// </summary>
    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] StartInvestigationRequest request)
    {
        // Validate path ngay tại controller layer — defense in depth
        if (!request.EvidencePath.StartsWith("/cases/"))
            return BadRequest("Evidence path must be under /cases/");

        if (!System.IO.File.Exists(request.EvidencePath))
            return BadRequest($"File not found: {request.EvidencePath}");

        var evidence = new EvidenceFile
        {
            FileName = Path.GetFileName(request.EvidencePath),
            FullPath = request.EvidencePath,
            Type = DetectEvidenceType(request.EvidencePath),
            SizeBytes = new FileInfo(request.EvidencePath).Length
        };

        // Chạy investigation trong background — không block HTTP response
        // Client dùng SignalR để nhận update realtime
        _ = Task.Run(async () =>
        {
            try
            {
                var investigation = await _orchestrator.RunInvestigationAsync(evidence);
                _investigations[investigation.Id] = investigation;

                // Notify React dashboard qua SignalR
                await _hub.PushCompletedAsync(
                    investigation.Id.ToString(),
                    investigation.Stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Investigation failed for {Path}", request.EvidencePath);
            }
        });

        return Ok(new
        {
            Message = "Investigation started. Connect to SignalR hub to receive realtime updates.",
            EvidenceFile = evidence.FileName,
            EvidenceType = evidence.Type.ToString()
        });
    }

    /// <summary>
    /// GET /api/investigation/{id}
    /// Lấy kết quả investigation theo ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public IActionResult Get(Guid id)
    {
        if (!_investigations.TryGetValue(id, out var investigation))
            return NotFound($"Investigation {id} not found");

        return Ok(investigation);
    }

    /// <summary>
    /// GET /api/investigation
    /// Danh sách tất cả investigations
    /// </summary>
    [HttpGet]
    public IActionResult GetAll() => Ok(_investigations.Values
        .OrderByDescending(i => i.StartedAt)
        .Select(i => new
        {
            i.Id,
            i.Status,
            FileName = i.EvidenceFile.FileName,
            i.StartedAt,
            i.Stats
        }));

    private static EvidenceType DetectEvidenceType(string path) =>
        Path.GetExtension(path).ToLower() switch
        {
            ".e01" or ".dd" or ".vmdk" or ".raw" => EvidenceType.DiskImage,
            ".dmp" or ".mem" => EvidenceType.MemoryDump,
            ".evtx" or ".log" => EvidenceType.LogFile,
            ".pcap" or ".pcapng" => EvidenceType.NetworkCapture,
            _ => EvidenceType.Unknown
        };
}

public class StartInvestigationRequest
{
    public string EvidencePath { get; set; } = string.Empty;
}