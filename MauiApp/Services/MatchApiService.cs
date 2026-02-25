using System.Net.Http.Json;
using MauiApp.Models;

namespace MauiApp.Services;

/// <summary>
/// Service for accessing match history from the API
/// </summary>

public class MatchApiService : IMatchApiService
{
    private readonly HttpClient _httpClient;
    private const string BaseUrl = "http://localhost:5000/api/matches";

    public MatchApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Legacy interface method for compatibility
    public Task<List<MatchModel>> GetAllMatchesAsync()
        => GetAllMatchesAsync(null, null, null, null, 50);

    public async Task<List<MatchModel>> GetAllMatchesAsync(
        string? strategy = null,
        string? result = null,
        DateTime? from = null,
        DateTime? to = null,
        int limit = 50)
    {
        try
        {
            var query = new List<string>();
            if (!string.IsNullOrWhiteSpace(strategy))
                query.Add($"strategy={Uri.EscapeDataString(strategy)}");
            if (!string.IsNullOrWhiteSpace(result))
                query.Add($"result={Uri.EscapeDataString(result)}");
            if (from.HasValue)
                query.Add($"from={from.Value:yyyy-MM-dd}");
            if (to.HasValue)
                query.Add($"to={to.Value:yyyy-MM-dd}");
            if (limit > 0)
                query.Add($"limit={limit}");
            var url = BaseUrl;
            if (query.Count > 0)
                url += "?" + string.Join("&", query);
            var matches = await _httpClient.GetFromJsonAsync<List<MatchModel>>(url);
            return matches ?? new List<MatchModel>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching matches: {ex.Message}");
            return new List<MatchModel>();
        }
    }

    public async Task<MatchModel?> GetMatchByIdAsync(int id)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<MatchModel>($"{BaseUrl}/{id}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching match {id}: {ex.Message}");
            return null;
        }
    }

    public async Task<MatchStatisticsModel> GetStatisticsAsync()
    {
        try
        {
            var stats = await _httpClient.GetFromJsonAsync<MatchStatisticsModel>($"{BaseUrl}/statistics");
            return stats ?? new MatchStatisticsModel();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching statistics: {ex.Message}");
            return new MatchStatisticsModel();
        }
    }

    public async Task<MatchModel?> GetOngoingMatchAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<MatchModel>($"{BaseUrl}/ongoing");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null; // No ongoing match
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching ongoing match: {ex.Message}");
            return null;
        }
    }

    public async Task<MatchModel?> UpdateMatchAsync(int id, UpdateMatchModel updateModel)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync($"{BaseUrl}/{id}", updateModel);
            
            if (!response.IsSuccessStatusCode)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating match {id}: {response.StatusCode}");
                return null;
            }

            return await response.Content.ReadFromJsonAsync<MatchModel>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error updating match {id}: {ex.Message}");
            return null;
        }
    }

    public async Task<List<StrategyPerformanceModel>> GetStrategyPerformanceAsync()
    {
        try
        {
            var url = "http://localhost:5000/api/analytics/by-strategy";
            var data = await _httpClient.GetFromJsonAsync<List<StrategyPerformanceModel>>(url);
            return data ?? new List<StrategyPerformanceModel>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching strategy analytics: {ex.Message}");
            return new List<StrategyPerformanceModel>();
        }
    }
}
