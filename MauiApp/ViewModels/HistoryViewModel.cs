using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Models;
using MauiApp.Services;

namespace MauiApp.ViewModels;

/// <summary>
/// Simplified ViewModel for the History page - optimized for performance
/// </summary>
public partial class HistoryViewModel : ObservableObject
{
    private readonly ISimpleMatchRepository _repository;
    private bool _filtersInitialized = false;
    private CancellationTokenSource? _filterCts = null;
    // Filter properties for server-side filtering
    [ObservableProperty]
    private List<string> _strategies = new() { "All", "Aggressive", "Economic", "Defensive", "Balanced" };

    [ObservableProperty]
    private string _selectedStrategy = "All";

    [ObservableProperty]
    private List<string> _results = new() { "All", "Win", "Loss", "Ongoing" };

    [ObservableProperty]
    private string _selectedResult = "All";

    [ObservableProperty]
    private DateTime _fromDate = DateTime.Today.AddYears(-1);

    [ObservableProperty]
    private DateTime _toDate = DateTime.Today;

    [ObservableProperty]
    private ObservableCollection<MatchModel> _matches = new();

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private bool _hasNoMatches;

    [ObservableProperty]
    private string _statusMessage = "Loading...";

    [ObservableProperty]
    private bool _isOnline;

    public HistoryViewModel(ISimpleMatchRepository repository)
    {
        _repository = repository;
    }

    // Debounce helper for live filtering
    private void DebounceFilterChange()
    {
        try
        {
            _filterCts?.Cancel();
            _filterCts = new CancellationTokenSource();
            var token = _filterCts.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(250, token);
                    if (!token.IsCancellationRequested)
                    {
                        await LoadMatchesAsync(forceRefresh: false);
                    }
                }
                catch (TaskCanceledException) { }
            }, token);
        }
        catch { }
    }

    // When filters change, reload matches on the fly (debounced).
    partial void OnSelectedStrategyChanged(string value)
    {
        if (!_filtersInitialized) return;
        DebounceFilterChange();
    }

    partial void OnSelectedResultChanged(string value)
    {
        if (!_filtersInitialized) return;
        DebounceFilterChange();
    }

    partial void OnFromDateChanged(DateTime value)
    {
        if (!_filtersInitialized) return;
        DebounceFilterChange();
    }

    partial void OnToDateChanged(DateTime value)
    {
        if (!_filtersInitialized) return;
        DebounceFilterChange();
    }

    [RelayCommand]
    private async Task PageAppearingAsync()
    {
        await LoadMatchesAsync(forceRefresh: false);
        // after initial load, allow filter changes to trigger live updates
        _filtersInitialized = true;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await LoadMatchesAsync(forceRefresh: false);
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadMatchesAsync(forceRefresh: true);
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        SelectedStrategy = "All";
        SelectedResult = "All";
        FromDate = DateTime.Today.AddYears(-1);
        ToDate = DateTime.Today;
        await LoadMatchesAsync(forceRefresh: false);
    }

    [RelayCommand]
    private async Task MatchTappedAsync(MatchModel match)
    {
        if (match == null)
            return;

        try
        {
            await Shell.Current.DisplayAlertAsync(
                $"{match.Race} - {match.Result}",
                $"Duration: {match.DurationSeconds}s\n" +
                $"Workers Built: {match.FinalWorkerCount}\n" +
                $"Military Built: {match.FinalMilitaryCount}\n" +
                $"Minerals Gathered: {match.FinalMinerals}\n" +
                $"Gas Gathered: {match.FinalGas}\n" +
                $"Expanded: {(match.DidExpand ? "Yes" : "No")}\n" +
                $"Upgrades: {match.UpgradesCompleted}\n" +
                $"Strategy: {match.Strategy}",
                "OK");
        }
        catch { }
    }

    private async Task LoadMatchesAsync(bool forceRefresh)
    {
        IsRefreshing = true;
        StatusMessage = forceRefresh ? "Syncing..." : "Loading...";

        try
        {
            // Get matches from repository with filters (server-side)
            var sentinelFrom = DateTime.Today.AddYears(-1);
            var sentinelTo = DateTime.Today;
            var matches = await _repository.GetMatchesAsync(
                forceRefresh,
                SelectedStrategy != "All" ? SelectedStrategy : null,
                SelectedResult != "All" ? SelectedResult : null,
                FromDate.Date != sentinelFrom.Date ? FromDate : (DateTime?)null,
                ToDate.Date != sentinelTo.Date ? ToDate : (DateTime?)null,
                50);

            // Update UI on main thread - REPLACE entire collection
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Matches = new ObservableCollection<MatchModel>(matches);

                HasNoMatches = Matches.Count == 0;
                IsOnline = _repository.IsOnline;

                // Set status message
                if (!IsOnline)
                {
                    var lastSync = _repository.LastSyncTime;
                    StatusMessage = lastSync.HasValue 
                        ? $"Offline - Last sync: {lastSync.Value.ToLocalTime():MM/dd HH:mm}"
                        : "Offline - No cached data";
                }
                else
                {
                    StatusMessage = $"✓ Online - {Matches.Count} matches";
                }

                System.Diagnostics.Debug.WriteLine($"[HistoryVM] UI updated, Matches.Count={Matches.Count}");
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HistoryVM] ERROR: {ex}");
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (Shell.Current != null)
                {
                    await Shell.Current.DisplayAlertAsync("Error", ex.Message, "OK");
                }
                StatusMessage = $"Error: {ex.Message}";
                HasNoMatches = true;
                Matches = new ObservableCollection<MatchModel>();
            });
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                IsRefreshing = false;
            });
        }
    }
}
