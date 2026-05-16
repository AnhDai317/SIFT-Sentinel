using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.MCP.Models;

/// <summary>
/// Structured response returned to Claude AI after a tool invocation.
/// All SIFT tool output is normalised through this contract — never raw stdout.
/// </summary>
public class McpResponse
{
    public bool Success { get; set; }
 
    /// <summary>Tóm tắt kết quả — Claude đọc cái này trước</summary>
    public string Summary { get; set; } = string.Empty;
 
    /// <summary>
    /// Dữ liệu chi tiết dạng JSON.
    /// Đã được parse và chuẩn hóa — Claude không nhận raw output.
    /// </summary>
    public object? Data { get; set; }
 
    /// <summary>Các artifacts đáng ngờ để Claude ưu tiên phân tích</summary>
    public List<SuspiciousItem> SuspiciousItems { get; set; } = new();
 
    /// <summary>Tool chạy mất bao lâu (milliseconds)</summary>
    public long ExecutionMs { get; set; }
 
    /// <summary>Nếu lỗi, lý do là gì</summary>
    public string? ErrorMessage { get; set; }
 
    /// <summary>
    /// Gợi ý bước tiếp theo cho Claude.
    /// Ví dụ: "Nên chạy AmcacheTool để verify các executable tìm thấy"
    /// </summary>
    public List<string> SuggestedNextSteps { get; set; } = new();
}
 
public class SuspiciousItem
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;  // "Critical", "High", "Medium", "Low"
    public string TraceReference { get; set; } = string.Empty;  // Để trace back về Loki log
}