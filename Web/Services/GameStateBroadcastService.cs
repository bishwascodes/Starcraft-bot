using Microsoft.AspNetCore.SignalR;
using Shared;
using Web.DTOs;
using Web.Hubs;

namespace Web.Services;

/// <summary>
/// Background service that broadcasts game state via SignalR every 2-3 seconds
/// </summary>
public class GameStateBroadcastService : BackgroundService
{
    private readonly IHubContext<GameStateHub> _hubContext;
    private readonly MyStarcraftBot _bot;
    private readonly ILogger<GameStateBroadcastService> _logger;
    private readonly TimeSpan _broadcastInterval = TimeSpan.FromSeconds(2.5);

    public GameStateBroadcastService(
        IHubContext<GameStateHub> hubContext,
        MyStarcraftBot bot,
        ILogger<GameStateBroadcastService> logger)
    {
        _hubContext = hubContext;
        _bot = bot;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("GameStateBroadcastService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Only broadcast if bot is in an active game
                if (_bot.InGame)
                {
                    var gameState = new GameStateDto
                    {
                        WorkerCount = _bot.WorkerCount,
                        MilitaryCount = _bot.MilitaryCount,
                        Minerals = _bot.Minerals,
                        Gas = _bot.Gas,
                        StrategyMode = _bot.CurrentStrategy.ToString(),
                        SupplyUsed = _bot.SupplyUsed,
                        SupplyTotal = _bot.SupplyTotal,
                        HasExpanded = _bot.HasExpanded,
                        EnemyScouted = _bot.EnemyLocationDiscovered,
                        FrameCount = _bot.CurrentFrame,
                        GameTimeSeconds = _bot.CurrentFrame / 24, // 24 frames per second
                        Timestamp = DateTime.UtcNow
                    };

                    await _hubContext.Clients.Group("GameUpdates")
                        .SendAsync("ReceiveGameState", gameState, stoppingToken);

                    _logger.LogDebug("Broadcasted game state: Frame {Frame}, Workers: {Workers}, Military: {Military}",
                        gameState.FrameCount, gameState.WorkerCount, gameState.MilitaryCount);
                }

                await Task.Delay(_broadcastInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when service is stopping
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error broadcasting game state");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("GameStateBroadcastService stopped");
    }
}
