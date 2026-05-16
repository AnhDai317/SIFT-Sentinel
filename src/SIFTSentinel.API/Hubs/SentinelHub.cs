using Microsoft.AspNetCore.SignalR;

namespace SIFTSentinel.API.Hubs;

/// <summary>
/// SignalR Hub — stream log realtime từ C# backend → React dashboard.
/// 
/// SIGNALR LÀ GÌ?
/// Thông thường, web browser phải "hỏi" server mới nhận được data (HTTP request/response).
/// SignalR cho phép server CHỦ ĐỘNG đẩy data về browser ngay khi có — không cần browser hỏi.
/// 
/// Kết quả: React dashboard cập nhật realtime khi AI đang phân tích:
/// - Panel bên phải hiển thị log stream ngay khi tool chạy xong
/// - Không cần refresh trang
/// - Judges thấy AI "đang nghĩ" trong thời gian thực
/// </summary>
public class SentinelHub : Hub
{
    /// <summary>
    /// Client (React) gọi method này để join vào group của 1 investigation cụ thể.
    /// Sau đó chỉ nhận log của investigation đó, không bị lẫn với investigation khác.
    /// </summary>
    public async Task JoinInvestigation(string investigationId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, investigationId);
        await Clients.Caller.SendAsync("Joined", $"Connected to investigation: {investigationId}");
    }

    public async Task LeaveInvestigation(string investigationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, investigationId);
    }
}

/// <summary>
/// Extension methods để push events từ bất kỳ đâu trong C# backend.
/// </summary>
public static class SentinelHubExtensions
{
    /// <summary>Push 1 audit event về tất cả clients đang xem investigation này</summary>
    public static async Task PushAuditEventAsync(
        this IHubContext<SentinelHub> hub,
        string investigationId,
        object auditEvent)
    {
        await hub.Clients
            .Group(investigationId)
            .SendAsync("AuditEvent", auditEvent);
    }

    /// <summary>Push khi có finding mới được xác nhận</summary>
    public static async Task PushFindingAsync(
        this IHubContext<SentinelHub> hub,
        string investigationId,
        object finding)
    {
        await hub.Clients
            .Group(investigationId)
            .SendAsync("NewFinding", finding);
    }

    /// <summary>Push khi investigation hoàn thành</summary>
    public static async Task PushCompletedAsync(
        this IHubContext<SentinelHub> hub,
        string investigationId,
        object summary)
    {
        await hub.Clients
            .Group(investigationId)
            .SendAsync("InvestigationComplete", summary);
    }
}