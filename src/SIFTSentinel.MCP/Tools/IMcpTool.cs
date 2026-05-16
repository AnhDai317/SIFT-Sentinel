using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.MCP.Tools;

/// <summary>
/// Interface chung cho TẤT CẢ SIFT tools trong hệ thống.
/// 
/// ĐÂY LÀ "HỘP KÍNH" CỦA HỆ THỐNG:
/// Claude AI chỉ được gọi các class implement interface này.
/// Không có cách nào để AI vượt qua layer này để gọi shell trực tiếp.
/// 
/// Mỗi tool phải implement:
/// 1. Kiểm tra file chứng cứ có tồn tại và nằm trong /cases/ không
/// 2. Tính checksum trước khi chạy
/// 3. Chạy SIFT tool tương ứng (chỉ read-only operations)
/// 4. Parse output thành JSON chuẩn
/// 5. Tính checksum sau khi chạy — phải khớp với trước
/// 6. Trả về ToolResult chuẩn hóa
/// </summary>
public interface IMcpTool
{
    /// <summary>Tên tool — dùng để log và route request</summary>
    string ToolName { get; }

    /// <summary>Mô tả tool này làm gì — Claude AI đọc cái này để quyết định dùng tool nào</summary>
    string Description { get; }

    /// <summary>
    /// Chạy tool với đường dẫn file chứng cứ.
    /// 
    /// evidencePath: PHẢI bắt đầu bằng /cases/ — MCP server validate trước khi chạy
    /// options: Các tùy chọn bổ sung (ví dụ: filter theo timestamp, keyword)
    /// </summary>
    Task<ToolResult> ExecuteAsync(string evidencePath, Dictionary<string, string>? options = null);

    /// <summary>Tool này có thể xử lý loại file chứng cứ này không</summary>
    bool CanHandle(EvidenceType evidenceType);
}