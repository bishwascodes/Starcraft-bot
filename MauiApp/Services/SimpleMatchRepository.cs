using MauiApp.Models;

namespace MauiApp.Services;

/// <summary>
/// Simplified repository with Preferences-based caching
/// </summary>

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

    // Legacy interface method for compatibility
    public Task<List<MatchModel>> GetMatchesAsync(bool forceRefresh = false)
        => GetMatchesAsync(forceRefresh, null, null, null, null, 50);

    public async Task<List<MatchModel>> GetMatchesAsync(
        bool forceRefresh = false,
        string? strategy = null,
        string? result = null,
        DateTime? from = null,
        DateTime? to = null,
        int limit = 50)
    {
        // If offline, return filtered cache immediately
        if (!IsOnline)
        {
            var cached = await _cacheService.GetCachedMatchesAsync();
            var filteredCache = cached.AsQueryable();
            if (!string.IsNullOrWhiteSpace(strategy))
                filteredCache = filteredCache.Where(m => !string.IsNullOrWhiteSpace(m.Strategy) && m.Strategy.Equals(strategy, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(result))
                filteredCache = filteredCache.Where(m => !string.IsNullOrWhiteSpace(m.Result) && m.Result.Equals(result, StringComparison.OrdinalIgnoreCase));
            if (from.HasValue)
                filteredCache = filteredCache.Where(m => m.StartTime >= from.Value);
            if (to.HasValue)
                filteredCache = filteredCache.Where(m => m.StartTime <= to.Value);
            return filteredCache.OrderByDescending(m => m.StartTime).Take(limit > 0 ? limit : 50).ToList();
        }

        // If online and force refresh, fetch from API
        if (forceRefresh)
        {
            try
            {
                var apiMatches = await _apiService.GetAllMatchesAsync(strategy, result, from, to, limit);
                if (apiMatches != null)
                {
                    if (apiMatches.Count > 0)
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
            var apiMatches = await _apiService.GetAllMatchesAsync(strategy, result, from, to, limit);
            if (apiMatches != null)
            {
                if (apiMatches.Count > 0)
                {
                    // Save to cache in background (don't await)
                    _ = Task.Run(async () => await _cacheService.SaveMatchesCacheAsync(apiMatches));
                }

                // Return API response even if empty (honor filters)
                return apiMatches;
            }
        }
        catch
        {
            // API failed, use cache
            var cached = await _cacheService.GetCachedMatchesAsync();
            var filteredCache = cached.AsQueryable();
            if (!string.IsNullOrWhiteSpace(strategy))
                filteredCache = filteredCache.Where(m => !string.IsNullOrWhiteSpace(m.Strategy) && m.Strategy.Equals(strategy, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(result))
                filteredCache = filteredCache.Where(m => !string.IsNullOrWhiteSpace(m.Result) && m.Result.Equals(result, StringComparison.OrdinalIgnoreCase));
            if (from.HasValue)
                filteredCache = filteredCache.Where(m => m.StartTime >= from.Value);
            if (to.HasValue)
                filteredCache = filteredCache.Where(m => m.StartTime <= to.Value);
            return filteredCache.OrderByDescending(m => m.StartTime).Take(limit > 0 ? limit : 50).ToList();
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

    public async Task<List<StrategyPerformanceModel>> GetStrategyPerformanceAsync(bool forceRefresh = false)
    {
        // No caching for strategy analytics, always fetch from API if online
        if (IsOnline)
        {
            try
            {
                return await _apiService.GetStrategyPerformanceAsync();
            }
            catch { }
        }
        return new List<StrategyPerformanceModel>();
    }
}
