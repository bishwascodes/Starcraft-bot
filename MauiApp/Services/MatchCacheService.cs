using System.Text.Json;
using MauiApp.Models;

namespace MauiApp.Services;

/// <summary>
/// Preferences-based cache service
/// </summary>
public interface IMatchCacheService
{
    Task<List<MatchModel>> GetCachedMatchesAsync();
    Task SaveMatchesCacheAsync(List<MatchModel> matches);
    Task<MatchStatisticsModel?> GetCachedStatisticsAsync();
    Task SaveStatisticsCacheAsync(MatchStatisticsModel statistics);
    Task ClearCacheAsync();
}

public class MatchCacheService : IMatchCacheService
{
    private const string MATCHES_KEY = "cached_matches";
    private const string STATS_KEY = "cached_statistics";
    private const string LAST_SYNC_KEY = "last_sync_time";

    public Task<List<MatchModel>> GetCachedMatchesAsync()
    {
        try
        {
            var json = Preferences.Default.Get(MATCHES_KEY, string.Empty);
            if (string.IsNullOrEmpty(json))
                return Task.FromResult(new List<MatchModel>());

            var matches = JsonSerializer.Deserialize<List<MatchModel>>(json);
            return Task.FromResult(matches ?? new List<MatchModel>());
        }
        catch
        {
            return Task.FromResult(new List<MatchModel>());
        }
    }

    public Task SaveMatchesCacheAsync(List<MatchModel> matches)
    {
        try
        {
            var json = JsonSerializer.Serialize(matches);
            Preferences.Default.Set(MATCHES_KEY, json);
            Preferences.Default.Set(LAST_SYNC_KEY, DateTime.UtcNow.ToString("O"));
            return Task.CompletedTask;
        }
        catch
        {
            return Task.CompletedTask;
        }
    }

    public Task<MatchStatisticsModel?> GetCachedStatisticsAsync()
    {
        try
        {
            var json = Preferences.Default.Get(STATS_KEY, string.Empty);
            if (string.IsNullOrEmpty(json))
                return Task.FromResult<MatchStatisticsModel?>(null);

            var stats = JsonSerializer.Deserialize<MatchStatisticsModel>(json);
            return Task.FromResult(stats);
        }
        catch
        {
            return Task.FromResult<MatchStatisticsModel?>(null);
        }
    }

    public Task SaveStatisticsCacheAsync(MatchStatisticsModel statistics)
    {
        try
        {
            var json = JsonSerializer.Serialize(statistics);
            Preferences.Default.Set(STATS_KEY, json);
            return Task.CompletedTask;
        }
        catch
        {
            return Task.CompletedTask;
        }
    }

    public Task ClearCacheAsync()
    {
        Preferences.Default.Remove(MATCHES_KEY);
        Preferences.Default.Remove(STATS_KEY);
        Preferences.Default.Remove(LAST_SYNC_KEY);
        return Task.CompletedTask;
    }

    public DateTime? GetLastSyncTime()
    {
        var syncTime = Preferences.Default.Get(LAST_SYNC_KEY, string.Empty);
        if (string.IsNullOrEmpty(syncTime))
            return null;

        if (DateTime.TryParse(syncTime, out var result))
            return result;

        return null;
    }
}
