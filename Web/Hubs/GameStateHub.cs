using Microsoft.AspNetCore.SignalR;
using Web.DTOs;

namespace Web.Hubs;

/// <summary>
/// SignalR hub for broadcasting real-time game state updates
/// </summary>
public class GameStateHub : Hub
{
    private readonly ILogger<GameStateHub> _logger;

    public GameStateHub(ILogger<GameStateHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Subscribe to game state updates
    /// </summary>
    public async Task SubscribeToUpdates()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "GameUpdates");
        _logger.LogInformation("Client {ConnectionId} subscribed to game updates", Context.ConnectionId);
    }

    /// <summary>
    /// Unsubscribe from game state updates
    /// </summary>
    public async Task UnsubscribeFromUpdates()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "GameUpdates");
        _logger.LogInformation("Client {ConnectionId} unsubscribed from game updates", Context.ConnectionId);
    }

    /// <summary>
    /// Broadcast game state to all subscribed clients (called by background service)
    /// </summary>
    public async Task BroadcastGameState(GameStateDto state)
    {
        await Clients.Group("GameUpdates").SendAsync("ReceiveGameState", state);
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
