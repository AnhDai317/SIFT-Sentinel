namespace SIFTSentinel.MCP.Models;

/// <summary>
/// Represents a tool invocation request arriving from Claude AI via the MCP protocol.
/// </summary>
public class McpRequest
{
    /// <summary>Tool nào Claude muốn gọi: "MFTTimeline", "Amcache", "Prefetch", "Registry"</summary>
    public string ToolName { get; set; } = string.Empty;
 
    /// <summary>Đường dẫn file chứng cứ — phải bắt đầu bằng /cases/</summary>
    public string EvidencePath { get; set; } = string.Empty;
 
    /// <summary>ID phiên điều tra — để group log trong Loki</summary>
    public Guid InvestigationId { get; set; }
 
    /// <summary>Đang ở vòng lặp self-correction thứ mấy</summary>
    public int Iteration { get; set; }
 
    /// <summary>
    /// Lý do Claude gọi tool này là gì.
    /// Bắt buộc — giúp Audit Trail có ý nghĩa hơn.
    /// Ví dụ: "Kiểm tra xem có executable nào chạy từ temp folder không"
    /// </summary>
    public string Reasoning { get; set; } = string.Empty;
 
    /// <summary>Tùy chọn bổ sung: filter theo thời gian, keyword, v.v.</summary>
    public Dictionary<string, string>? Options { get; set; }
}