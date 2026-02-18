using MauiApp.Models;

namespace MauiApp.Services;

/// <summary>
/// Repository pattern combining API and local database with offline support
/// </summary>
public interface IMatchRepository
{
    Task<List<MatchModel>> GetAllMatchesAsync(bool forceRefresh = false);
    Task<MatchModel?> GetMatchByIdAsync(int id);
    Task<MatchStatisticsModel> GetStatisticsAsync(bool forceRefresh = false);
    Task<MatchModel?> GetOngoingMatchAsync();
    Task RefreshFromApiAsync();
    bool IsOnline { get; }
}

public class MatchRepository : IMatchRepository
{
    private readonly IMatchApiService _apiService;
    private readonly IMatchDatabaseService _databaseService;
    private readonly IConnectivity _connectivity;

    public MatchRepository(
        IMatchApiService apiService,
        IMatchDatabaseService databaseService,
        IConnectivity connectivity)
    {
        _apiService = apiService;
        _databaseService = databaseService;
        _connectivity = connectivity;
    }

    public bool IsOnline => _connectivity.NetworkAccess == NetworkAccess.Internet;

    public async Task<List<MatchModel>> GetAllMatchesAsync(bool forceRefresh = false)
    {
        if (forceRefresh && IsOnline)
        {
            await RefreshFromApiAsync();
        }

        // If online and not forced, try API first, fallback to cache
        if (IsOnline && !forceRefresh)
        {
            var apiMatches = await _apiService.GetAllMatchesAsync();
            if (apiMatches.Count > 0)
            {
                // Update cache
                await UpdateCacheAsync(apiMatches);
                return apiMatches;
            }
        }

        // Return cached data
        return await _databaseService.GetAllMatchesAsync();
    }

    public async Task<MatchModel?> GetMatchByIdAsync(int id)
    {
        if (IsOnline)
        {
            var match = await _apiService.GetMatchByIdAsync(id);
            if (match != null)
            {
                await _databaseService.SaveMatchAsync(match);
                return match;
            }
        }

        return await _databaseService.GetMatchByIdAsync(id);
    }

    public async Task<MatchStatisticsModel> GetStatisticsAsync(bool forceRefresh = false)
    {
        if (IsOnline && (forceRefresh || true)) // Always fetch latest stats if online
        {
            var stats = await _apiService.GetStatisticsAsync();
            if (stats.TotalMatches > 0)
            {
                return stats;
            }
        }

        return await _databaseService.GetStatisticsAsync();
    }

    public async Task<MatchModel?> GetOngoingMatchAsync()
    {
        if (IsOnline)
        {
            return await _apiService.GetOngoingMatchAsync();
        }

        var cached = await _databaseService.GetAllMatchesAsync();
        return cached.FirstOrDefault(m => m.Result == "Ongoing");
    }

    public async Task RefreshFromApiAsync()
    {
        if (!IsOnline)
            return;

        var apiMatches = await _apiService.GetAllMatchesAsync();
        await UpdateCacheAsync(apiMatches);
    }

    private async Task UpdateCacheAsync(List<MatchModel> matches)
    {
        foreach (var match in matches)
        {
            await _databaseService.SaveMatchAsync(match);
        }
    }
}
