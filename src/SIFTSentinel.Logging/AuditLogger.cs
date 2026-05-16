using System.Text;
using System.Text.Json;
using SIFTSentinel.Logging.Models;

namespace SIFTSentinel.Logging;

/// <summary>
/// Gửi AuditEvent lên Grafana Loki qua HTTP API.
/// 
/// LOKI LÀ GÌ?
/// Loki giống như một cái kho lưu trữ log đặc biệt.
/// Thay vì lưu vào file text bình thường, Loki lưu log có cấu trúc
/// và cho phép query bằng ngôn ngữ LogQL (giống SQL nhưng cho log).
/// 
/// Grafana kết nối vào Loki để visualize — judges nhìn vào dashboard
/// thay vì đọc file log thô.
/// </summary>
public class AuditLogger
{
    private readonly HttpClient _httpClient;
    private readonly string _lokiUrl;
    private readonly string _serviceName;

    public AuditLogger(HttpClient httpClient, string lokiUrl, string serviceName = "sift-sentinel")
    {
        _httpClient = httpClient;
        _lokiUrl = lokiUrl.TrimEnd('/');
        _serviceName = serviceName;
    }

    /// <summary>
    /// Ghi 1 audit event lên Loki.
    /// Được gọi ở MỌI bước trong hệ thống — từ gọi tool đến AI reasoning.
    /// </summary>
    public async Task LogAsync(AuditEvent auditEvent)
    {
        // Loki nhận log theo format Loki Push API
        // Format: { "streams": [{ "stream": { labels }, "values": [[timestamp, message]] }] }
        var lokiPayload = new
        {
            streams = new[]
            {
                new
                {
                    stream = BuildLabels(auditEvent),   // Labels giúp filter trong Grafana
                    values = new[]
                    {
                        new[]
                        {
                            // Loki dùng nanoseconds timestamp
                            (auditEvent.Timestamp.ToUnixTimeMilliseconds() * 1_000_000).ToString(),
                            JsonSerializer.Serialize(auditEvent)  // Toàn bộ event dưới dạng JSON
                        }
                    }
                }
            }
        };

        var json = JsonSerializer.Serialize(lokiPayload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.PostAsync($"{_lokiUrl}/loki/api/v1/push", content);
            // Không throw nếu Loki lỗi — không để logging làm crash hệ thống chính
            if (!response.IsSuccessStatusCode)
            {
                Console.Error.WriteLine($"[AuditLogger] Loki push failed: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            // Log ra console nhưng không throw
            Console.Error.WriteLine($"[AuditLogger] Exception: {ex.Message}");
        }
    }

    /// <summary>
    /// Helper để log nhanh khi tool được gọi.
    /// Thay vì phải tạo AuditEvent thủ công mỗi lần.
    /// </summary>
    public Task LogToolCalledAsync(Guid investigationId, int iteration, string toolName, string description)
        => LogAsync(new AuditEvent
        {
            InvestigationId = investigationId,
            Iteration = iteration,
            EventType = AuditEventType.ToolCalled,
            ToolName = toolName,
            Description = description,
            Labels = new Dictionary<string, string>
            {
                ["tool"] = toolName,
                ["phase"] = "execution"
            }
        });

    /// <summary>Helper để log khi AI tự sửa lại finding</summary>
    public Task LogSelfCorrectionAsync(Guid investigationId, int iteration, string reason)
        => LogAsync(new AuditEvent
        {
            InvestigationId = investigationId,
            Iteration = iteration,
            EventType = AuditEventType.SelfCorrection,
            Description = $"AI self-corrected: {reason}",
            Labels = new Dictionary<string, string>
            {
                ["event"] = "self-correction",
                ["phase"] = "validation"
            }
        });

    /// <summary>
    /// Xây dựng labels cho Loki stream.
    /// Labels này dùng để filter trong Grafana:
    /// ví dụ: {service="sift-sentinel", event_type="ToolCalled"}
    /// </summary>
    private Dictionary<string, string> BuildLabels(AuditEvent auditEvent)
    {
        var labels = new Dictionary<string, string>
        {
            ["service"] = _serviceName,
            ["event_type"] = auditEvent.EventType.ToString(),
            ["investigation_id"] = auditEvent.InvestigationId.ToString(),
            ["iteration"] = auditEvent.Iteration.ToString()
        };

        // Merge labels từ event
        foreach (var (key, value) in auditEvent.Labels)
            labels[key] = value;

        return labels;
    }
}