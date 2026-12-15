namespace Backend.Hubs;

using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

public class NotificationHub : Hub
{
    private readonly ILogger<NotificationHub> _logger;

    public NotificationHub(ILogger<NotificationHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
        var clientId = Context.User?.FindFirst("ClientId")?.Value ?? "unknown";

        _logger.LogInformation("Client connected: {UserId} from client {ClientId}", userId, clientId);
        
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
        _logger.LogInformation("Client disconnected: {UserId}", userId);

        await base.OnDisconnectedAsync(exception);
    }

    // Send notification to specific user
    public async Task SendUserNotification(string userId, string title, string message)
    {
        await Clients.User(userId).SendAsync("ReceiveNotification", new
        {
            Title = title,
            Message = message,
            Timestamp = DateTime.UtcNow
        });
    }

    // Broadcast notification to all clients in a group (e.g., by ClientId)
    public async Task SendGroupNotification(string groupName, string title, string message)
    {
        await Clients.Group(groupName).SendAsync("ReceiveNotification", new
        {
            Title = title,
            Message = message,
            Timestamp = DateTime.UtcNow
        });
    }

    // Real-time visitor check-in notification
    public async Task NotifyVisitorCheckIn(string visitorName, string hostName)
    {
        var clientId = Context.User?.FindFirst("ClientId")?.Value ?? "unknown";
        await Clients.Group($"client-{clientId}").SendAsync("VisitorCheckIn", new
        {
            VisitorName = visitorName,
            HostName = hostName,
            Timestamp = DateTime.UtcNow
        });
    }

    // Real-time occupancy update
    public async Task NotifyOccupancyUpdate(int currentOccupancy, int totalCapacity)
    {
        var clientId = Context.User?.FindFirst("ClientId")?.Value ?? "unknown";
        await Clients.Group($"client-{clientId}").SendAsync("OccupancyUpdate", new
        {
            CurrentOccupancy = currentOccupancy,
            TotalCapacity = totalCapacity,
            OccupancyRate = (currentOccupancy * 100.0) / totalCapacity,
            Timestamp = DateTime.UtcNow
        });
    }

    // Real-time invoice status update
    public async Task NotifyInvoiceStatusChange(Guid invoiceId, string newStatus, decimal amount)
    {
        var clientId = Context.User?.FindFirst("ClientId")?.Value ?? "unknown";
        await Clients.Group($"client-{clientId}").SendAsync("InvoiceStatusUpdate", new
        {
            InvoiceId = invoiceId,
            Status = newStatus,
            Amount = amount,
            Timestamp = DateTime.UtcNow
        });
    }

    // Join client group for broadcast messages
    public async Task JoinClientGroup(string clientId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"client-{clientId}");
        _logger.LogInformation("User {UserId} joined group client-{ClientId}", 
            Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, clientId);
    }

    // Leave client group
    public async Task LeaveClientGroup(string clientId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"client-{clientId}");
        _logger.LogInformation("User {UserId} left group client-{ClientId}", 
            Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, clientId);
    }
}
