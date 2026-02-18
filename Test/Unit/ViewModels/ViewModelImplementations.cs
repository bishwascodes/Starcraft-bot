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
// EventTimelineViewModel implementation for testing
public class EventTimelineViewModel
{
    private readonly IEventApiService _eventApiService;
    private readonly IMatchApiService _matchApiService;

    public EventTimelineViewModel(IEventApiService eventApiService, IMatchApiService matchApiService)
    {
        _eventApiService = eventApiService;
        _matchApiService = matchApiService;
        LoadEventsCommand = new RelayCommand(LoadEventsAsync);
        ManualRefreshCommand = new RelayCommand(ManualRefreshAsync);
    }

    public ObservableCollection<GameEventModel> CurrentMatchEvents { get; set; } = new();
    public ObservableCollection<GameEventModel> PastMatchEvents { get; set; } = new();
    public bool HasEvents { get; set; }
    public bool HasCurrentMatch { get; set; }
    public bool HasPastEvents { get; set; }
    public string NoEventsMessage { get; set; } = "No events to display";
    public string CurrentMatchInfo { get; set; } = "No active match";
    public bool IsRefreshing { get; set; }

    public ICommand LoadEventsCommand { get; }
    public ICommand ManualRefreshCommand { get; }

    private async Task LoadEventsAsync()
    {
        await LoadEventsInternalAsync(false);
    }

    private async Task ManualRefreshAsync()
    {
        await LoadEventsInternalAsync(true);
    }

    private async Task LoadEventsInternalAsync(bool isManualRefresh)
    {
        if (isManualRefresh)
            IsRefreshing = true;

        try
        {
            var matches = await _matchApiService.GetAllMatchesAsync();

            // Auto-close abandoned matches
            var thirtyMinutesAgo = DateTime.UtcNow.AddMinutes(-30);
            var staleMatches = matches?.Where(m => m.Result == "Ongoing" && m.EndTime == null && m.StartTime <= thirtyMinutesAgo).ToList() ?? new List<MatchModel>();

            foreach (var staleMatch in staleMatches)
            {
                var updateModel = new UpdateMatchModel
                {
                    Result = "Loss",
                    FinalWorkerCount = staleMatch.FinalWorkerCount,
                    FinalMilitaryCount = staleMatch.FinalMilitaryCount,
                    FinalMinerals = staleMatch.FinalMinerals,
                    FinalGas = staleMatch.FinalGas,
                    DidExpand = staleMatch.DidExpand,
                    UpgradesCompleted = staleMatch.UpgradesCompleted,
                    TotalMilitaryCreated = staleMatch.TotalMilitaryCreated
                };
                await _matchApiService.UpdateMatchAsync(staleMatch.Id, updateModel);
            }

            if (staleMatches.Any())
                matches = await _matchApiService.GetAllMatchesAsync();

            var currentMatch = matches?.Where(m => m.Result == "Ongoing" && m.EndTime == null && m.StartTime > thirtyMinutesAgo)
                .OrderByDescending(m => m.StartTime).FirstOrDefault();

            var pastMatches = matches?.Where(m => m.Result != "Ongoing" && m.EndTime != null)
                .OrderByDescending(m => m.StartTime).Take(3).ToList() ?? new List<MatchModel>();

            var currentEvents = new List<GameEventModel>();
            if (currentMatch != null)
            {
                currentEvents = await _eventApiService.GetEventsByMatchAsync(currentMatch.Id);
                var elapsed = (DateTime.UtcNow - currentMatch.StartTime).TotalMinutes;
                CurrentMatchInfo = $"Current Match - {currentMatch.Result} - {(int)elapsed} min - {currentEvents.Count} events";
                HasCurrentMatch = true;
            }
            else
            {
                CurrentMatchInfo = "No active match";
                HasCurrentMatch = false;
            }

            var pastEvents = new List<GameEventModel>();
            foreach (var match in pastMatches)
            {
                var matchEvents = await _eventApiService.GetEventsByMatchAsync(match.Id);
                pastEvents.AddRange(matchEvents);
            }

            CurrentMatchEvents = new ObservableCollection<GameEventModel>(currentEvents.OrderByDescending(e => e.Timestamp));
            PastMatchEvents = new ObservableCollection<GameEventModel>(pastEvents.OrderByDescending(e => e.Timestamp));
            
            HasEvents = CurrentMatchEvents.Any() || PastMatchEvents.Any();
            HasPastEvents = PastMatchEvents.Any();
            NoEventsMessage = HasEvents ? "" : "No events recorded yet";
        }
        catch (Exception ex)
        {
            CurrentMatchEvents.Clear();
            PastMatchEvents.Clear();
            HasEvents = false;
            HasCurrentMatch = false;
            HasPastEvents = false;
            NoEventsMessage = $"Failed to load events: {ex.Message}";
        }
        finally
        {
            if (isManualRefresh)
                IsRefreshing = false;
        }
    }
}

// LiveDashboardViewModel implementation for testing
public class LiveDashboardViewModel
{
    private readonly ISignalRService? _signalRService;

    public LiveDashboardViewModel(ISignalRService? signalRService)
    {
        _signalRService = signalRService;
        ConnectCommand = new RelayCommand(ConnectAsync);
        DisconnectCommand = new RelayCommand(DisconnectAsync);
        PageDisappearingCommand = new RelayCommand(DisconnectAsync);

        if (_signalRService != null)
        {
            _signalRService.GameStateReceived += OnGameStateReceived;
            _signalRService.ConnectionChanged += OnConnectionChanged;
        }
    }

    public bool IsConnected { get; set; }
    public string ConnectionStatus { get; set; } = "Disconnected";
    public string ConnectionColor { get; set; } = "Red";
    public int WorkerCount { get; set; }
    public int MilitaryCount { get; set; }
    public int Minerals { get; set; }
    public int Gas { get; set; }
    public string StrategyMode { get; set; } = "-";
    public string Supply { get; set; } = "0/0";
    public int FrameCount { get; set; }
    public int GameTimeSeconds { get; set; }
    public string GameTime { get; set; } = "0:00";
    public bool HasExpanded { get; set; }
    public bool EnemyScouted { get; set; }
    public string ExpandedText { get; set; } = "No";
    public string ScoutedText { get; set; } = "No";

    public ICommand ConnectCommand { get; }
    public ICommand DisconnectCommand { get; }
    public ICommand PageDisappearingCommand { get; }

    private async Task ConnectAsync()
    {
        if (_signalRService != null)
            await _signalRService.ConnectAsync();
    }

    private async Task DisconnectAsync()
    {
        if (_signalRService != null)
            await _signalRService.DisconnectAsync();
    }

    private void OnGameStateReceived(object? sender, GameStateModel state)
    {
        WorkerCount = state.WorkerCount;
        MilitaryCount = state.MilitaryCount;
        Minerals = state.Minerals;
        Gas = state.Gas;
        StrategyMode = state.StrategyMode;
        Supply = $"{state.SupplyUsed}/{state.SupplyTotal}";
        FrameCount = state.FrameCount;
        GameTimeSeconds = state.GameTimeSeconds;
        GameTime = $"{state.GameTimeSeconds / 60}:{state.GameTimeSeconds % 60:D2}";
        HasExpanded = state.HasExpanded;
        EnemyScouted = state.EnemyScouted;
        ExpandedText = state.HasExpanded ? "Yes" : "No";
        ScoutedText = state.EnemyScouted ? "Yes" : "No";
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        IsConnected = isConnected;
        ConnectionStatus = isConnected ? "Connected" : "Disconnected";
        ConnectionColor = isConnected ? "Green" : "Red";
    }
}