using MauiApp.Models;

namespace MauiApp.Services;

/// <summary>
/// Simplified repository with Preferences-based caching
/// </summary>
public interface ISimpleMatchRepository
{
    Task<List<MatchModel>> GetMatchesAsync(bool forceRefresh = false);
    Task<MatchStatisticsModel> GetStatisticsAsync(bool forceRefresh = false);
    bool IsOnline { get; }
    DateTime? LastSyncTime { get; }
}

public class SimpleMatchRepository : ISimpleMatchRepository
{
    private readonly IMatchApiService _apiService;
    private readonly IMatchCacheService _cacheService;
    private readonly IConnectivity _connectivity;

    public SimpleMatchRepository(
        IMatchApiService apiService,
        IMatchCacheService cacheService,
        IConnectivity connectivity)
    {
        _apiService = apiService;
        _cacheService = cacheService;
        _connectivity = connectivity;
    }

    public bool IsOnline => _connectivity.NetworkAccess == NetworkAccess.Internet;

    public DateTime? LastSyncTime => (_cacheService as MatchCacheService)?.GetLastSyncTime();

    public async Task<List<MatchModel>> GetMatchesAsync(bool forceRefresh = false)
    {
        // If offline, return cache immediately
        if (!IsOnline)
        {
            return await _cacheService.GetCachedMatchesAsync();
        }

        // If online and force refresh, fetch from API
        if (forceRefresh)
        {
            try
            {
                var apiMatches = await _apiService.GetAllMatchesAsync();
                if (apiMatches.Count > 0)
                {
                    await _cacheService.SaveMatchesCacheAsync(apiMatches);
                    return apiMatches;
                }
            }
            catch
            {
                // API failed, return cache
                return await _cacheService.GetCachedMatchesAsync();
            }
        }

        // Try API first, fallback to cache
        try
        {
            var apiMatches = await _apiService.GetAllMatchesAsync();
            if (apiMatches.Count > 0)
            {
                // Save to cache in background (don't await)
                _ = Task.Run(async () => await _cacheService.SaveMatchesCacheAsync(apiMatches));
                return apiMatches;
            }
        }
        catch
        {
            // API failed, use cache
        }

        return await _cacheService.GetCachedMatchesAsync();
    }

    public async Task<MatchStatisticsModel> GetStatisticsAsync(bool forceRefresh = false)
    {
        // If offline, return cache
        if (!IsOnline)
        {
            return await _cacheService.GetCachedStatisticsAsync() ?? new MatchStatisticsModel();
        }

        // Try API first
        try
        {
            var apiStats = await _apiService.GetStatisticsAsync();
            if (apiStats.TotalMatches > 0)
            {
                // Save to cache in background
                _ = Task.Run(async () => await _cacheService.SaveStatisticsCacheAsync(apiStats));
                return apiStats;
            }
        }
        catch
        {
            // API failed, use cache
        }

        return await _cacheService.GetCachedStatisticsAsync() ?? new MatchStatisticsModel();
    }
}
