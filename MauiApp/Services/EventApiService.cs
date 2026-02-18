using MauiApp.Models;
using System.Net.Http.Json;

namespace MauiApp.Services;

public interface IEventApiService
{
    Task<List<GameEventModel>> GetEventsByMatchAsync(int matchId);
}

public class EventApiService : IEventApiService
{
    private readonly HttpClient _httpClient;

    public EventApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<GameEventModel>> GetEventsByMatchAsync(int matchId)
    {
        try
        {
            var events = await _httpClient.GetFromJsonAsync<List<GameEventModel>>($"/api/events/matches/{matchId}");
            return events ?? new List<GameEventModel>();
        }
        catch
        {
            return new List<GameEventModel>();
        }
    }
}
