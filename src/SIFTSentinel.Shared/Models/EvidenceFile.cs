namespace SIFTSentinel.Shared.Models;

/// <summary>
/// Đại diện cho một file chứng cứ được đưa vào hệ thống.
/// 
/// QUAN TRỌNG VỀ BẢO MẬT:
/// - ChecksumBefore và ChecksumAfter phải luôn khớp nhau
/// - Nếu khác nhau → file đã bị modify → evidence spoliation → vô hiệu hóa toàn bộ investigation
/// - Đây là lý do MCP Server không bao giờ cho AI gọi shell trực tiếp
/// </summary>
public class EvidenceFile
{
    /// <summary>ID duy nhất của file chứng cứ trong phiên điều tra</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Tên file gốc, ví dụ: "disk_image.E01", "memory.dmp"</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Đường dẫn tuyệt đối trên SIFT Workstation.
    /// MCP Server chỉ cho phép path bắt đầu bằng /cases/ — không nơi nào khác.
    /// </summary>
    public string FullPath { get; set; } = string.Empty;

    /// <summary>Loại file: DiskImage, MemoryDump, LogFile, NetworkCapture</summary>
    public EvidenceType Type { get; set; }

    /// <summary>SHA256 hash tính TRƯỚC khi phân tích — để chứng minh file chưa bị đụng vào</summary>
    public string ChecksumBefore { get; set; } = string.Empty;

    /// <summary>SHA256 hash tính SAU khi phân tích — phải bằng ChecksumBefore</summary>
    public string ChecksumAfter { get; set; } = string.Empty;

    /// <summary>File có còn nguyên vẹn không? (ChecksumBefore == ChecksumAfter)</summary>
    public bool IsIntact => ChecksumBefore == ChecksumAfter && !string.IsNullOrEmpty(ChecksumBefore);

    /// <summary>Thời điểm file được đưa vào hệ thống</summary>
    public DateTime IngestedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Kích thước file tính bằng bytes</summary>
    public long SizeBytes { get; set; }
}

public enum EvidenceType
{
    DiskImage,      // File .E01, .dd, .vmdk
    MemoryDump,     // File .dmp, .mem, .raw  
    LogFile,        // Windows Event Log, Syslog
    NetworkCapture, // .pcap, .pcapng
    Unknown
}