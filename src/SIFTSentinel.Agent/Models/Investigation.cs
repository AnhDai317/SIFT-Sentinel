using SIFTSentinel.MCP.Models;
using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.Agent.Models;

/// <summary>
/// State của toàn bộ một phiên điều tra.
/// Được tạo khi user submit evidence file và sống đến khi investigation hoàn thành.
/// </summary>
public class Investigation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public EvidenceFile EvidenceFile { get; set; } = new();
    public InvestigationStatus Status { get; set; } = InvestigationStatus.Pending;
    public int CurrentIteration { get; set; }

    /// <summary>Tất cả findings đã được validate qua SelfCorrectionLoop</summary>
    public List<Finding> Findings { get; set; } = new();

    /// <summary>Log của từng vòng lặp — để trace back trong Grafana</summary>
    public List<IterationLog> IterationLogs { get; set; } = new();

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public string? Warning { get; set; }

    /// <summary>Tóm tắt thống kê cho Accuracy Report</summary>
    public InvestigationStats Stats => new()
    {
        TotalFindings = Findings.Count,
        ConfirmedFindings = Findings.Count(f => f.IsConfirmed),
        InferredFindings = Findings.Count(f => !f.IsConfirmed),
        CriticalCount = Findings.Count(f => f.Severity == SeverityLevel.Critical),
        HighCount = Findings.Count(f => f.Severity == SeverityLevel.High),
        TotalIterations = CurrentIteration + 1
    };
}

/// <summary>
/// Một phát hiện cụ thể từ AI.
/// 
/// QUAN TRỌNG: Phân biệt rõ Confirmed vs Inferred
/// - Confirmed: Có tool output cụ thể chứng minh
/// - Inferred: AI suy luận từ nhiều dấu hiệu, chưa có bằng chứng trực tiếp
/// Đây là yêu cầu của hackathon — không được gộp chung 2 loại này.
/// </summary>
