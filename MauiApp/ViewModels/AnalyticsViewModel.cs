using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Models;
using MauiApp.Services;
using Microcharts;
using SkiaSharp;

namespace MauiApp.ViewModels;

/// <summary>
/// ViewModel for the Analytics page with charts and statistics
/// </summary>
public partial class AnalyticsViewModel : ObservableObject
{
    private readonly ISimpleMatchRepository _repository;

    [ObservableProperty]
    private MatchStatisticsModel _statistics = new();

    [ObservableProperty]
    private Chart? _winLossChart;

    [ObservableProperty]
    private Chart? _gamePlayDurationChart;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private bool _hasData;

    public AnalyticsViewModel(ISimpleMatchRepository repository)
    {
        _repository = repository;
    }

    [RelayCommand]
    private async Task PageAppearingAsync()
    {
        System.Diagnostics.Debug.WriteLine("[AnalyticsViewModel] PageAppearingAsync called");
        await LoadDataAsync(forceRefresh: false);
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await LoadDataAsync(forceRefresh: false);
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadDataAsync(forceRefresh: true);
    }

    private async Task LoadDataAsync(bool forceRefresh)
    {
        System.Diagnostics.Debug.WriteLine($"[AnalyticsViewModel] LoadDataAsync called, forceRefresh={forceRefresh}");
        IsRefreshing = true;

        try
        {
            // Load statistics
            Statistics = await _repository.GetStatisticsAsync(forceRefresh);
            System.Diagnostics.Debug.WriteLine($"[AnalyticsViewModel] Statistics loaded: TotalMatches={Statistics.TotalMatches}");

            // Load matches for charts
            var matches = await _repository.GetMatchesAsync(forceRefresh);
            System.Diagnostics.Debug.WriteLine($"[AnalyticsViewModel] Loaded {matches.Count} matches");

            // Update UI on main thread
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                HasData = matches.Count > 0;

                if (HasData)
                {
                    CreateWinLossChart();
                    CreateGamePlayDurationChart(matches);
                }

                System.Diagnostics.Debug.WriteLine($"[AnalyticsViewModel] HasData={HasData}");
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AnalyticsViewModel] Error in LoadDataAsync: {ex.Message}");
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to load analytics: {ex.Message}", "OK");
                HasData = false;
            });
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                IsRefreshing = false;
                System.Diagnostics.Debug.WriteLine("[AnalyticsViewModel] LoadDataAsync completed");
            });
        }
    }

    private void CreateWinLossChart()
    {
        var entries = new List<ChartEntry>();

        if (Statistics.TotalWins > 0)
        {
            entries.Add(new ChartEntry(Statistics.TotalWins)
            {
                Label = "Wins",
                ValueLabel = Statistics.TotalWins.ToString(),
                Color = SKColor.Parse("#4CAF50") // Green
            });
        }

        if (Statistics.TotalLosses > 0)
        {
            entries.Add(new ChartEntry(Statistics.TotalLosses)
            {
                Label = "Losses",
                ValueLabel = Statistics.TotalLosses.ToString(),
                Color = SKColor.Parse("#F44336") // Red
            });
        }

        if (Statistics.OngoingMatches > 0)
        {
            entries.Add(new ChartEntry(Statistics.OngoingMatches)
            {
                Label = "Ongoing",
                ValueLabel = Statistics.OngoingMatches.ToString(),
                Color = SKColor.Parse("#FF9800") // Orange
            });
        }

        WinLossChart = new DonutChart
        {
            Entries = entries,
            LabelTextSize = 40,
            BackgroundColor = SKColors.Transparent
        };
    }

    private void CreateGamePlayDurationChart(List<MatchModel> matches)
    {
        var completedMatches = matches
            .Where(m => m.Result != "Ongoing" && m.DurationSeconds.HasValue)
            .OrderBy(m => m.StartTime)
            .Take(10) // Last 10 matches
            .ToList();

        if (completedMatches.Count == 0)
        {
            GamePlayDurationChart = null;
            return;
        }

        var colorPalette = new[]
        {
            "#FF1493", "#00CED1", "#FFD700", "#FF6347", "#7B68EE",
            "#32CD32", "#FF69B4", "#1E90FF", "#FFA500", "#9370DB"
        };

        var entries = completedMatches.Select((match, index) => new ChartEntry(match.DurationSeconds!.Value)
        {
            Label = $"M{index + 1}",
            ValueLabel = $"{match.DurationSeconds}s",
            Color = SKColor.Parse(colorPalette[index % colorPalette.Length])
        }).ToList();

        GamePlayDurationChart = new LineChart
        {
            Entries = entries,
            LabelTextSize = 42,
            LineMode = LineMode.Spline,
            LineSize = 8,
            PointMode = PointMode.Circle,
            PointSize = 18,
            BackgroundColor = SKColors.Transparent,
            LabelOrientation = Orientation.Horizontal,
            ValueLabelOrientation = Orientation.Horizontal
        };
    }
}
