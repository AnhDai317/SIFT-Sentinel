namespace SIFTSentinel.Shared.Models;

/// <summary>
/// Output chuẩn hóa từ MỌI SIFT tool.
/// 
/// Tại sao cần class này?
/// MFTECmd trả về CSV, Volatility trả về text thuần, AmcacheParser trả về JSON —
/// mỗi tool có format khác nhau. Class này chuẩn hóa tất cả về 1 format
/// để Claude AI không cần biết tool nào trả về gì — chỉ đọc ToolResult là đủ.
/// </summary>
public class ToolResult
{
    /// <summary>Tool nào đã chạy: "MFTECmd", "AmcacheParser", "PECmd", "RECmd"</summary>
    public string ToolName { get; set; } = string.Empty;

    /// <summary>Lệnh thực tế đã chạy — log lại để Audit Trail</summary>
    public string CommandExecuted { get; set; } = string.Empty;

    /// <summary>Tool chạy thành công không</summary>
    public bool Success { get; set; }

    /// <summary>
    /// Dữ liệu kết quả đã được parse thành JSON.
    /// Claude AI chỉ nhìn thấy field này — không bao giờ thấy raw output của tool.
    /// </summary>
    public object? ParsedData { get; set; }

    /// <summary>Tóm tắt ngắn gọn để đưa vào context của Claude (tiết kiệm token)</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Số dòng/record tìm thấy</summary>
    public int RecordCount { get; set; }

    /// <summary>Tool chạy mất bao lâu</summary>
    public TimeSpan ExecutionTime { get; set; }

    /// <summary>Thời điểm tool được gọi — quan trọng cho Audit Trail</summary>
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Nếu tool lỗi, lý do lỗi là gì</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Các artifact đáng ngờ tìm thấy trong lần chạy này</summary>
    public List<SuspiciousArtifact> SuspiciousFindings { get; set; } = new();
}

/// <summary>Một artifact cụ thể được đánh dấu là đáng ngờ</summary>
public class SuspiciousArtifact
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SeverityLevel Severity { get; set; }

    /// <summary>Dòng/record cụ thể trong raw data — để trace back khi cần</summary>
    public string RawReference { get; set; } = string.Empty;
}