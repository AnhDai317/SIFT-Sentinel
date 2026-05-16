using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using CsvHelper;
using SIFTSentinel.Shared.Models;

namespace SIFTSentinel.MCP.Tools;

/// <summary>
/// Wrap MFTECmd.exe — tool phân tích Master File Table của Windows.
/// 
/// MFT LÀ GÌ?
/// Mỗi ổ đĩa Windows có một file đặc biệt gọi là $MFT (Master File Table).
/// Nó ghi lại LỊCH SỬ của mọi file từng tồn tại trên máy:
/// - File được tạo lúc nào
/// - Bị xóa lúc nào  
/// - Được truy cập lúc nào
/// - Tên file là gì
/// 
/// Hacker xóa file độc hại sau khi tấn công → nhưng $MFT vẫn còn dấu vết.
/// MFTECmd đọc $MFT và xuất ra timeline — điều tra viên dùng để tái hiện lại
/// toàn bộ những gì xảy ra trên máy theo thứ tự thời gian.
/// </summary>
public class MftTimelineTool : IMcpTool
{
    private readonly string _siftToolsBasePath;
    private const string ALLOWED_BASE_PATH = "/cases/";

    public string ToolName => "MFTTimeline";
    public string Description => "Phân tích Master File Table ($MFT) để tạo timeline hoạt động của file system. " +
                                  "Phát hiện file độc hại đã bị xóa, thời điểm tấn công, và các file bất thường.";

    public MftTimelineTool(string siftToolsBasePath)
    {
        _siftToolsBasePath = siftToolsBasePath;
    }

    public bool CanHandle(EvidenceType evidenceType)
        => evidenceType == EvidenceType.DiskImage;

    public async Task<ToolResult> ExecuteAsync(string evidencePath, Dictionary<string, string>? options = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new ToolResult
        {
            ToolName = ToolName,
            ExecutedAt = DateTime.UtcNow
        };

        // BƯỚC 1: Validate path — đây là security boundary quan trọng nhất
        // AI không thể yêu cầu phân tích file ngoài /cases/
        if (!IsPathAllowed(evidencePath))
        {
            result.Success = false;
            result.ErrorMessage = $"Security violation: Path '{evidencePath}' is not allowed. " +
                                   $"Only paths under '{ALLOWED_BASE_PATH}' are permitted.";
            return result;
        }

        if (!File.Exists(evidencePath))
        {
            result.Success = false;
            result.ErrorMessage = $"Evidence file not found: {evidencePath}";
            return result;
        }

        // BƯỚC 2: Tính checksum TRƯỚC khi phân tích
        var checksumBefore = await ComputeSha256Async(evidencePath);

        // BƯỚC 3: Chạy MFTECmd
        // MFTECmd là .NET tool — tương thích native với C# backend
        var outputDir = Path.Combine("/tmp/sift-sentinel", Guid.NewGuid().ToString());
        Directory.CreateDirectory(outputDir);
        var outputCsv = Path.Combine(outputDir, "mft_timeline.csv");

        var command = BuildCommand(evidencePath, outputCsv, options);
        result.CommandExecuted = command;

        var (exitCode, stdout, stderr) = await RunProcessAsync(command);

        if (exitCode != 0)
        {
            result.Success = false;
            result.ErrorMessage = $"MFTECmd failed (exit {exitCode}): {stderr}";
            stopwatch.Stop();
            result.ExecutionTime = stopwatch.Elapsed;
            return result;
        }

        // BƯỚC 4: Parse CSV output → JSON chuẩn hóa
        // Claude AI chỉ nhận JSON — không bao giờ nhận raw CSV
        var parsedEntries = await ParseMftCsvAsync(outputCsv);

        // BƯỚC 5: Tìm artifacts đáng ngờ
        var suspicious = AnalyzeForSuspiciousActivity(parsedEntries);

        // BƯỚC 6: Tính checksum SAU — phải khớp với trước
        var checksumAfter = await ComputeSha256Async(evidencePath);
        if (checksumBefore != checksumAfter)
        {
            // Đây là trường hợp rất nghiêm trọng — không bao giờ nên xảy ra
            result.Success = false;
            result.ErrorMessage = "CRITICAL: Evidence file integrity violation! " +
                                   "File was modified during analysis. Investigation compromised.";
            return result;
        }

        // BƯỚC 7: Đóng gói kết quả
        stopwatch.Stop();
        result.Success = true;
        result.RecordCount = parsedEntries.Count;
        result.ExecutionTime = stopwatch.Elapsed;
        result.SuspiciousFindings = suspicious;
        result.ParsedData = new
        {
            TotalEntries = parsedEntries.Count,
            // Chỉ trả về 100 entries đầu tiên để tránh overflow context window của Claude
            // Claude sẽ quyết định có cần query thêm không
            Entries = parsedEntries.Take(100),
            SuspiciousCount = suspicious.Count,
            TimeRange = parsedEntries.Count > 0 ? new
            {
                Earliest = parsedEntries.Min(e => e.CreatedOn),
                Latest = parsedEntries.Max(e => e.LastModified)
            } : null
        };

        // Tóm tắt ngắn gọn để Claude hiểu nhanh mà không cần đọc hết data
        result.Summary = $"MFT analysis complete: {parsedEntries.Count} entries found, " +
                          $"{suspicious.Count} suspicious artifacts detected. " +
                          $"Evidence integrity verified (SHA256 unchanged).";

        // Cleanup temp files
        Directory.Delete(outputDir, recursive: true);

        return result;
    }

    /// <summary>
    /// Chỉ cho phép path bắt đầu bằng /cases/
    /// Đây là architectural guardrail — không phải prompt-based
    /// </summary>
    private static bool IsPathAllowed(string path)
    {
        var normalizedPath = Path.GetFullPath(path);
        return normalizedPath.StartsWith(ALLOWED_BASE_PATH, StringComparison.OrdinalIgnoreCase);
    }

    private string BuildCommand(string evidencePath, string outputCsv, Dictionary<string, string>? options)
    {
        // MFTECmd.exe là .NET binary — chạy trực tiếp trên Linux với dotnet hoặc Wine
        // Trên SIFT Workstation đã có sẵn
        var cmd = $"MFTECmd -f \"{evidencePath}\" --csv \"{Path.GetDirectoryName(outputCsv)}\" --csvf \"{Path.GetFileName(outputCsv)}\"";

        // Nếu có filter theo thời gian
        if (options?.TryGetValue("startDate", out var startDate) == true)
            cmd += $" --sd {startDate}";
        if (options?.TryGetValue("endDate", out var endDate) == true)
            cmd += $" --ed {endDate}";

        return cmd;
    }

    private async Task<List<MftEntry>> ParseMftCsvAsync(string csvPath)
    {
        if (!File.Exists(csvPath)) return new List<MftEntry>();

        var entries = new List<MftEntry>();
        try
        {
            using var reader = new StreamReader(csvPath);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
            entries = await Task.Run(() => csv.GetRecords<MftEntry>().ToList());
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"CSV parse error: {ex.Message}");
        }
        return entries;
    }

    /// <summary>
    /// Phân tích MFT entries để tìm dấu hiệu bất thường.
    /// Đây là "domain knowledge" được hard-code — biết dấu hiệu nào là đáng ngờ.
    /// </summary>
    private List<SuspiciousArtifact> AnalyzeForSuspiciousActivity(List<MftEntry> entries)
    {
        var suspicious = new List<SuspiciousArtifact>();

        foreach (var entry in entries)
        {
            // Dấu hiệu 1: Executable trong temp folder — rất phổ biến với malware
            if (IsExecutable(entry.FileName) && IsInTempLocation(entry.FullPath))
            {
                suspicious.Add(new SuspiciousArtifact
                {
                    Name = entry.FileName,
                    Description = $"Executable found in temp location: {entry.FullPath}",
                    Severity = SeverityLevel.High,
                    RawReference = $"MFT Entry #{entry.EntryNumber}"
                });
            }

            // Dấu hiệu 2: File có tên hệ thống nhưng ở sai vị trí
            // Ví dụ: svchost.exe trong C:\Temp thay vì C:\Windows\System32
            if (IsSystemFileName(entry.FileName) && !IsSystemPath(entry.FullPath))
            {
                suspicious.Add(new SuspiciousArtifact
                {
                    Name = entry.FileName,
                    Description = $"System file name in non-system location: {entry.FullPath}",
                    Severity = SeverityLevel.Critical,
                    RawReference = $"MFT Entry #{entry.EntryNumber}"
                });
            }

            // Dấu hiệu 3: File bị xóa gần đây (Last Modified gần đây nhưng không còn tồn tại)
            if (entry.IsDeleted && entry.LastModified > DateTime.UtcNow.AddDays(-7))
            {
                suspicious.Add(new SuspiciousArtifact
                {
                    Name = entry.FileName,
                    Description = $"Recently deleted file: {entry.FullPath} (deleted within 7 days)",
                    Severity = SeverityLevel.Medium,
                    RawReference = $"MFT Entry #{entry.EntryNumber}"
                });
            }
        }

        return suspicious;
    }

    private static bool IsExecutable(string fileName) =>
        new[] { ".exe", ".dll", ".bat", ".ps1", ".vbs", ".cmd" }
            .Any(ext => fileName.EndsWith(ext, StringComparison.OrdinalIgnoreCase));

    private static bool IsInTempLocation(string path) =>
        path.Contains("\\Temp\\", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("\\tmp\\", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("\\AppData\\Local\\Temp", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("\\Public\\", StringComparison.OrdinalIgnoreCase);

    private static bool IsSystemFileName(string fileName) =>
        new[] { "svchost.exe", "lsass.exe", "csrss.exe", "winlogon.exe", "services.exe" }
            .Contains(fileName.ToLower());

    private static bool IsSystemPath(string path) =>
        path.Contains("\\Windows\\System32", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("\\Windows\\SysWOW64", StringComparison.OrdinalIgnoreCase);

    private static async Task<string> ComputeSha256Async(string filePath)
    {
        using var sha256 = SHA256.Create();
        await using var stream = File.OpenRead(filePath);
        var hash = await sha256.ComputeHashAsync(stream);
        return Convert.ToHexString(hash);
    }

    private static async Task<(int exitCode, string stdout, string stderr)> RunProcessAsync(string command)
    {
        var parts = command.Split(' ', 2);
        var psi = new ProcessStartInfo
        {
            FileName = parts[0],
            Arguments = parts.Length > 1 ? parts[1] : string.Empty,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(psi)!;
        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return (process.ExitCode, stdout, stderr);
    }
}

/// <summary>Model map với CSV output của MFTECmd</summary>
public class MftEntry
{
    public long EntryNumber { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }
    public DateTime LastModified { get; set; }
    public DateTime LastAccessed { get; set; }
    public bool IsDeleted { get; set; }
    public long FileSize { get; set; }
}