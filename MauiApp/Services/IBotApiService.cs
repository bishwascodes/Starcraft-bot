using MauiApp.Models;

namespace MauiApp.Services;

public interface IBotApiService
{
    Task<BotStateModel?> GetBotStatusAsync();
    Task<bool> SendCommandAsync(string command);
    Task<bool> SetSpeedAsync(string speed);
    Task<bool> SetStrategyAsync(string strategy);
    Task<bool> SetAutoPlayAsync(bool enabled);
}
