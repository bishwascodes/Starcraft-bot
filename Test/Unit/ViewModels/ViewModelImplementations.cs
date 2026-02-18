using System.Collections.ObjectModel;

namespace Test;

// HistoryViewModel implementation for testing
public class HistoryViewModel
{
    private readonly ISimpleMatchRepository _repository;

    public HistoryViewModel(ISimpleMatchRepository repository)
    {
        _repository = repository;
        LoadCommand = new RelayCommand(LoadAsync);
        RefreshCommand = new RelayCommand(RefreshAsync);
    }

    public ObservableCollection<MatchModel> Matches { get; set; } = new();
    public bool IsRefreshing { get; set; }
    public bool HasNoMatches { get; set; }
    public string StatusMessage { get; set; } = "Loading...";
    public bool IsOnline { get; set; }

    public ICommand LoadCommand { get; }
    public ICommand RefreshCommand { get; }

    private async Task LoadAsync()
    {
        await LoadMatchesAsync(forceRefresh: false);
    }

    private async Task RefreshAsync()
    {
        await LoadMatchesAsync(forceRefresh: true);
    }

    private async Task LoadMatchesAsync(bool forceRefresh)
    {
        IsRefreshing = true;
        StatusMessage = forceRefresh ? "Syncing..." : "Loading...";

        try
        {
            var matches = await _repository.GetMatchesAsync(forceRefresh);

            var recentMatches = matches
                .OrderByDescending(m => m.StartTime)
                .Take(50)
                .ToList();

            Matches = new ObservableCollection<MatchModel>(recentMatches);
            HasNoMatches = Matches.Count == 0;
            IsOnline = _repository.IsOnline;

            if (!IsOnline)
            {
                var lastSync = _repository.LastSyncTime;
                StatusMessage = lastSync.HasValue
                    ? $"⚠ Offline - Last sync: {lastSync.Value.ToLocalTime():MM/dd HH:mm}"
                    : "⚠ Offline - No cached data";
            }
            else
            {
                StatusMessage = $"✓ Online - {Matches.Count} matches";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            HasNoMatches = true;
            Matches = new ObservableCollection<MatchModel>();
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}

// AnalyticsViewModel implementation for testing
public class AnalyticsViewModel
{
    private readonly ISimpleMatchRepository _repository;

    public AnalyticsViewModel(ISimpleMatchRepository repository)
    {
        _repository = repository;
        LoadCommand = new RelayCommand(LoadAsync);
        RefreshCommand = new RelayCommand(RefreshAsync);
        Statistics = new MatchStatisticsModel();
    }

    public MatchStatisticsModel Statistics { get; set; }
    public bool HasData { get; set; }
    public bool IsRefreshing { get; set; }

    public ICommand LoadCommand { get; }
    public ICommand RefreshCommand { get; }

    private async Task LoadAsync()
    {
        await LoadDataAsync(forceRefresh: false);
    }

    private async Task RefreshAsync()
    {
        await LoadDataAsync(forceRefresh: true);
    }

    private async Task LoadDataAsync(bool forceRefresh)
    {
        IsRefreshing = true;

        try
        {
            Statistics = await _repository.GetStatisticsAsync(forceRefresh);
            var matches = await _repository.GetMatchesAsync(forceRefresh);

            HasData = matches.Count > 0;
        }
        catch
        {
            HasData = false;
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}

// SimpleMatchRepository implementation for testing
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

    public DateTime? LastSyncTime => null;

    public async Task<List<MatchModel>> GetMatchesAsync(bool forceRefresh = false)
    {
        if (!IsOnline)
        {
            return await _cacheService.GetCachedMatchesAsync();
        }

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
                return await _cacheService.GetCachedMatchesAsync();
            }
        }

        try
        {
            var apiMatches = await _apiService.GetAllMatchesAsync();
            if (apiMatches.Count > 0)
            {
                _ = Task.Run(async () => await _cacheService.SaveMatchesCacheAsync(apiMatches));
                return apiMatches;
            }
        }
        catch
        {
        }

        return await _cacheService.GetCachedMatchesAsync();
    }

    public async Task<MatchStatisticsModel> GetStatisticsAsync(bool forceRefresh = false)
    {
        if (!IsOnline)
        {
            return await _cacheService.GetCachedStatisticsAsync() ?? new MatchStatisticsModel();
        }

        try
        {
            var apiStats = await _apiService.GetStatisticsAsync();
            if (apiStats.TotalMatches > 0)
            {
                _ = Task.Run(async () => await _cacheService.SaveStatisticsCacheAsync(apiStats));
                return apiStats;
            }
        }
        catch
        {
        }

        return await _cacheService.GetCachedStatisticsAsync() ?? new MatchStatisticsModel();
    }
}
