using System.Net.Http.Json;
using MauiApp.Models;

namespace MauiApp.Services;

public class BotApiService : IBotApiService
{
    private readonly HttpClient _httpClient;

    public BotApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<BotStateModel?> GetBotStatusAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/bot/status");
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<BotStateModel>();
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"HTTP error fetching bot status: {ex.Message}");
            return null;
        }
        catch (TaskCanceledException ex)
        {
            Console.WriteLine($"Request timeout fetching bot status: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching bot status: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> SendCommandAsync(string command)
    {
        try
        {
            var commandModel = new BotCommandModel { Command = command };
            var response = await _httpClient.PostAsJsonAsync("/api/bot/command", commandModel);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"HTTP error sending command: {ex.Message}");
            return false;
        }
        catch (TaskCanceledException ex)
        {
            Console.WriteLine($"Request timeout sending command: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending command: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> SetSpeedAsync(string speed)
    {
        try
        {
            var response = await _httpClient.PostAsync($"/api/bot/speed/{speed}", null);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error setting speed: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> SetStrategyAsync(string strategy)
    {
        try
        {
            var strategyRequest = new { Strategy = strategy };
            var response = await _httpClient.PostAsJsonAsync("/api/bot/strategy", strategyRequest);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error setting strategy: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> SetAutoPlayAsync(bool enabled)
    {
        try
        {
            var request = new { Enabled = enabled };
            var response = await _httpClient.PostAsJsonAsync("/api/bot/autoplay", request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error setting auto-play: {ex.Message}");
            return false;
        }
    }
}
