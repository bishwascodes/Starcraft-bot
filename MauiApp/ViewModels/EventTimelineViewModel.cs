using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Collections;
using MauiApp.Models;
using MauiApp.Services;
using System.Collections.ObjectModel;
using System.Timers;

namespace MauiApp.ViewModels;

public partial class EventTimelineViewModel : ObservableObject, IDisposable
{
    private readonly IEventApiService _eventApiService;
    private readonly IMatchApiService _matchApiService;
    private System.Timers.Timer? _refreshTimer;
    private bool _isDisposed;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private bool _hasEvents;

    [ObservableProperty]
    private bool _hasCurrentMatch;

    [ObservableProperty]
    private bool _hasPastEvents;

    [ObservableProperty]
    private string _noEventsMessage = "No events to display";

    [ObservableProperty]
    private string _currentMatchInfo = "No active match";

    [ObservableProperty]
    private string _autoRefreshStatus = "Auto-refresh: Starting...";

    public ObservableRangeCollection<GameEventModel> CurrentMatchEvents { get; } = new();
    public ObservableRangeCollection<GameEventModel> PastMatchEvents { get; } = new();

    public EventTimelineViewModel(IEventApiService? eventApiService, IMatchApiService? matchApiService)
    {
        if (eventApiService == null || matchApiService == null)
        {
            System.Diagnostics.Debug.WriteLine("ERROR: EventApiService or MatchApiService is NULL in EventTimelineViewModel constructor!");
            // Set to prevent crashes
            _eventApiService = eventApiService!;
            _matchApiService = matchApiService!;
            return;
        }

        _eventApiService = eventApiService;
        _matchApiService = matchApiService;

        // Create timer that fires every 2 seconds
        _refreshTimer = new System.Timers.Timer(2000);
        _refreshTimer.Elapsed += OnTimerElapsed;
    }

    [RelayCommand]
    private async Task LoadEventsAsync()
    {
        await LoadEventsAsync(false);
    }

    [RelayCommand]
    private async Task ManualRefreshAsync()
    {
        await LoadEventsAsync(true);
    }

    private async Task LoadEventsAsync(bool isManualRefresh)
    {
        // Prevent concurrent refreshes
        if (isManualRefresh && IsRefreshing)
            return;

        // Only show refresh indicator for manual pull-to-refresh, not for auto-refresh
        if (isManualRefresh)
            IsRefreshing = true;

        try
        {
            var matches = await _matchApiService.GetAllMatchesAsync();
            
            // Auto-close abandoned matches (ongoing for more than 2 minutes)
            // This handles force-closed games that didn't trigger OnEnd
            var thirtyMinutesAgo = DateTime.UtcNow.AddMinutes(-2);
            var staleMatches = matches?
                .Where(m => m.Result == "Ongoing" && 
                           m.EndTime == null && 
                           m.StartTime <= thirtyMinutesAgo)
                .ToList() ?? new List<MatchModel>();

            // Automatically update stale matches to mark them as ended
            foreach (var staleMatch in staleMatches)
            {
                System.Diagnostics.Debug.WriteLine($"[EventTimeline] Auto-closing abandoned match ID {staleMatch.Id} (started {staleMatch.StartTime})");
                
                var updateModel = new UpdateMatchModel
                {
                    Result = "Loss", // Assume abandoned games are losses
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

            // Refresh match list after auto-closing stale matches
            if (staleMatches.Any())
            {
                matches = await _matchApiService.GetAllMatchesAsync();
            }
            
            // Find current (ongoing) match
            // Now only matches started within the last 30 minutes can be ongoing
            var currentMatch = matches?
                .Where(m => m.Result == "Ongoing" && 
                           m.EndTime == null && 
                           m.StartTime > thirtyMinutesAgo)
                .OrderByDescending(m => m.StartTime)
                .FirstOrDefault();

            // Get past matches (all completed matches)
            var pastMatches = matches?
                .Where(m => m.Result != "Ongoing" && m.EndTime != null)
                .OrderByDescending(m => m.StartTime)
                .Take(3) // Show events from last 3 completed matches
                .ToList() ?? new List<MatchModel>();

            // Load current match events
            var currentEvents = new List<GameEventModel>();
            string newMatchInfo = "No active match";
            bool newHasCurrentMatch = false;
            
            if (currentMatch != null)
            {
                currentEvents = await _eventApiService.GetEventsByMatchAsync(currentMatch.Id);
                
                var elapsed = currentMatch.EndTime.HasValue 
                    ? (currentMatch.EndTime.Value - currentMatch.StartTime).TotalMinutes
                    : (DateTime.UtcNow - currentMatch.StartTime).TotalMinutes;
                
                newMatchInfo = $"Current Match - {currentMatch.Result} - {(int)elapsed} min - {currentEvents.Count} events";
                newHasCurrentMatch = true;
            }

            // Load past match events
            var pastEvents = new List<GameEventModel>();
            foreach (var match in pastMatches)
            {
                var matchEvents = await _eventApiService.GetEventsByMatchAsync(match.Id);
                pastEvents.AddRange(matchEvents);
            }

            // Sort the new data
            var currentEventsOrdered = currentEvents.OrderByDescending(e => e.Timestamp).ToList();
            var pastEventsOrdered = pastEvents.OrderByDescending(e => e.Timestamp).ToList();

            // Check if there are actual NEW items (not just any change)
            var newCurrentItems = GetNewItems(CurrentMatchEvents, currentEventsOrdered);
            var newPastItems = GetNewItems(PastMatchEvents, pastEventsOrdered);
            var removedCurrentIds = GetRemovedItemIds(CurrentMatchEvents, currentEventsOrdered);
            var removedPastIds = GetRemovedItemIds(PastMatchEvents, pastEventsOrdered);

            // Check if match info has changed (e.g., Ongoing -> Completed)
            bool matchInfoChanged = CurrentMatchInfo != newMatchInfo || HasCurrentMatch != newHasCurrentMatch;
            
            // Check if collections have changed
            bool collectionsChanged = newCurrentItems.Any() || newPastItems.Any() || 
                                     removedCurrentIds.Any() || removedPastIds.Any() ||
                                     CurrentMatchEvents.Count != currentEventsOrdered.Count ||
                                     PastMatchEvents.Count != pastEventsOrdered.Count;

            System.Diagnostics.Debug.WriteLine($"[EventTimeline] Refresh - Match: {newMatchInfo}, MatchChanged: {matchInfoChanged}, CollectionsChanged: {collectionsChanged}, NewCurrent: {newCurrentItems.Count}, NewPast: {newPastItems.Count}");

            // Update UI if there are ANY changes (match status, events, etc.)
            if (matchInfoChanged || collectionsChanged)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    // Update match info only if changed
                    if (CurrentMatchInfo != newMatchInfo)
                        CurrentMatchInfo = newMatchInfo;
                    
                    if (HasCurrentMatch != newHasCurrentMatch)
                        HasCurrentMatch = newHasCurrentMatch;

                    // Replace entire collections with the complete, ordered data in one smooth operation
                    // This avoids incremental updates that can cause UI shakiness
                    CurrentMatchEvents.ReplaceRange(currentEventsOrdered);
                    PastMatchEvents.ReplaceRange(pastEventsOrdered);

                    // Update flags only if needed
                    var newHasPastEvents = PastMatchEvents.Any();
                    var newHasEvents = CurrentMatchEvents.Any() || PastMatchEvents.Any();
                    var newNoEventsMessage = newHasEvents ? "" : "No events recorded yet";

                    if (HasPastEvents != newHasPastEvents)
                        HasPastEvents = newHasPastEvents;
                    
                    if (HasEvents != newHasEvents)
                        HasEvents = newHasEvents;
                    
                    if (NoEventsMessage != newNoEventsMessage)
                        NoEventsMessage = newNoEventsMessage;

                    AutoRefreshStatus = $"Auto-refresh: Active - Updated: {DateTime.Now:HH:mm:ss}";
                });
            }
            else
            {
                // No changes detected, but still update timestamp to show we're checking
                System.Diagnostics.Debug.WriteLine($"[EventTimeline] No changes detected - skipping UI update");
                AutoRefreshStatus = $"Auto-refresh: Active - Checked: {DateTime.Now:HH:mm:ss}";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading events: {ex.Message}");
            
            // Only update UI on errors
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                CurrentMatchEvents.Clear();
                PastMatchEvents.Clear();
                HasEvents = false;
                HasCurrentMatch = false;
                HasPastEvents = false;
                NoEventsMessage = $"Failed to load events: {ex.Message}";
                AutoRefreshStatus = "Auto-refresh: Error";
            });
        }
        finally
        {
            // Only clear refresh indicator for manual refreshes
            if (isManualRefresh)
                IsRefreshing = false;
        }
    }

    /// <summary>
    /// Get only the new items that don't exist in the current collection
    /// </summary>
    private List<GameEventModel> GetNewItems(ObservableCollection<GameEventModel> current, List<GameEventModel> fetched)
    {
        var existingIds = new HashSet<int>(current.Select(e => e.Id));
        return fetched.Where(e => !existingIds.Contains(e.Id)).ToList();
    }

    /// <summary>
    /// Get IDs of items that exist in current but not in fetched (removed items)
    /// </summary>
    private HashSet<int> GetRemovedItemIds(ObservableCollection<GameEventModel> current, List<GameEventModel> fetched)
    {
        var fetchedIds = new HashSet<int>(fetched.Select(e => e.Id));
        return current.Where(e => !fetchedIds.Contains(e.Id)).Select(e => e.Id).ToHashSet();
    }

    [RelayCommand]
    private async Task PageAppearingAsync()
    {
        StartTimer();
        await LoadEventsAsync();
    }

    [RelayCommand]
    private void PageDisappearing()
    {
        StopTimer();
        Dispose();
    }

    private async void OnTimerElapsed(object? sender, ElapsedEventArgs e)
    {
        await LoadEventsAsync();
    }

    private void StartTimer()
    {
        if (!_isDisposed)
        {
            AutoRefreshStatus = "Auto-refresh: Active";
            _refreshTimer?.Start();
        }
    }

    private void StopTimer()
    {
        _refreshTimer?.Stop();
        AutoRefreshStatus = "Auto-refresh: Stopped";
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        
        if (_refreshTimer != null)
        {
            _refreshTimer.Stop();
            _refreshTimer.Elapsed -= OnTimerElapsed;
            _refreshTimer.Dispose();
            _refreshTimer = null;
        }
    }
}
