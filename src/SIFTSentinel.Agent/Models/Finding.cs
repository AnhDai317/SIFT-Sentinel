using SIFTSentinel.MCP.Models;
using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.Agent.Models;

/// <summary>
/// Represents a single forensic finding produced by Claude during an investigation.
/// Findings are explicitly classified to separate hard evidence from AI inference.
/// </summary>
public class Finding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SeverityLevel Severity { get; set; }

    /// <summary>
    /// TRUE nếu có tool output cụ thể chứng minh.
    /// FALSE nếu AI suy luận — cần điều tra thêm.
    /// </summary>
    public bool IsConfirmed { get; set; }

    /// <summary>Tool nào đã tìm ra finding này</summary>
    public string DiscoveredByTool { get; set; } = string.Empty;

    /// <summary>Iteration nào phát hiện ra finding này</summary>
    public int DiscoveredAtIteration { get; set; }

    /// <summary>Reference về Loki log để trace back</summary>
    public string AuditReference { get; set; } = string.Empty;

    /// <summary>Bước tiếp theo được khuyến nghị</summary>
    public List<string> RecommendedActions { get; set; } = new();
}



public class InvestigationStats
{
    public int TotalFindings { get; set; }
    public int ConfirmedFindings { get; set; }
    public int InferredFindings { get; set; }
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int TotalIterations { get; set; }
}

public enum InvestigationStatus
{
    Pending,
    Running,
    Completed,
    CompletedWithWarning,
    Failed
}
