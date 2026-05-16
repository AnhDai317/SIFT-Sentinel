namespace SIFTSentinel.Logging.Models;

/// <summary>
/// Schema của 1 audit event được gửi lên Loki.
/// 
/// Mỗi khi có BẤT KỲ hành động nào xảy ra trong hệ thống,
/// một AuditEvent được tạo ra và gửi lên Loki.
/// 
/// Judges có thể query Loki và trace ngược từ finding → tool execution → AI reasoning.
/// Đây là thứ giúp mình ăn điểm tối đa ở "Audit Trail Quality".
/// </summary>
public class AuditEvent
{
    /// <summary>ID duy nhất của event này</summary>
    public Guid EventId { get; set; } = Guid.NewGuid();

    /// <summary>Thuộc phiên điều tra nào</summary>
    public Guid InvestigationId { get; set; }

    /// <summary>Đang ở iteration thứ mấy của self-correction loop</summary>
    public int Iteration { get; set; }

    /// <summary>
    /// Loại event:
    /// - ToolCalled: MCP server vừa gọi 1 SIFT tool
    /// - AiReasoning: Claude vừa đưa ra suy luận
    /// - FindingConfirmed: AI xác nhận 1 finding
    /// - SelfCorrection: AI phát hiện mâu thuẫn và sửa lại
    /// - HallucinationDetected: Phát hiện AI đoán mò
    /// - EvidenceIntegrityCheck: Kiểm tra checksum file chứng cứ
    /// </summary>
    public AuditEventType EventType { get; set; }

    /// <summary>Mô tả chi tiết event này làm gì</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Tool nào được gọi (nếu là ToolCalled event)</summary>
    public string? ToolName { get; set; }

    /// <summary>Claude dùng bao nhiêu token cho bước này</summary>
    public int TokensUsed { get; set; }

    /// <summary>Bước này mất bao lâu</summary>
    public long DurationMs { get; set; }

    /// <summary>Timestamp chính xác — Loki dùng cái này để sort</summary>
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Metadata bổ sung dạng key-value</summary>
    public Dictionary<string, string> Labels { get; set; } = new();
}

public enum AuditEventType
{
    InvestigationStarted,
    EvidenceIngested,
    EvidenceIntegrityCheck,
    ToolCalled,
    ToolCompleted,
    AiReasoning,
    FindingConfirmed,
    FindingInferred,        // AI đưa ra inference, chưa confirmed
    SelfCorrection,         // AI tự sửa lại finding trước đó
    HallucinationDetected,  // Phát hiện AI hallucinate
    InvestigationCompleted,
    ReportGenerated
}