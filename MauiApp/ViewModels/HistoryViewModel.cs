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

    [RelayCommand]
    private async Task PageAppearingAsync()
    {
        await LoadMatchesAsync(forceRefresh: false);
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
    private async Task MatchTappedAsync(MatchModel match)
    {
        if (match == null)
            return;

        try
        {
            await Shell.Current.DisplayAlert(
                $"{match.Race} - {match.Result}",
                $"Duration: {match.DurationSeconds}s\n" +
                $"Workers: {match.FinalWorkerCount}\n" +
                $"Military: {match.FinalMilitaryCount}\n" +
                $"Expanded: {(match.DidExpand ? "Yes" : "No")}\n" +
                $"Upgrades: {match.UpgradesCompleted}",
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
            // Get matches (will use cache if offline)
            var matches = await _repository.GetMatchesAsync(forceRefresh);

            System.Diagnostics.Debug.WriteLine($"[HistoryVM] Got {matches.Count} matches");

            // Only load recent matches for performance (last 50)
            var recentMatches = matches
                .OrderByDescending(m => m.StartTime)
                .Take(50)
                .ToList();

            System.Diagnostics.Debug.WriteLine($"[HistoryVM] Will show {recentMatches.Count} matches");

            // Update UI on main thread - REPLACE entire collection
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Matches = new ObservableCollection<MatchModel>(recentMatches);

                HasNoMatches = Matches.Count == 0;
                IsOnline = _repository.IsOnline;

                // Set status message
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

                System.Diagnostics.Debug.WriteLine($"[HistoryVM] UI updated, Matches.Count={Matches.Count}");
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[HistoryVM] ERROR: {ex}");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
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
