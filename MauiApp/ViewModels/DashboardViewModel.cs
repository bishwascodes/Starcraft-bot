using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Models;
using MauiApp.Services;

namespace MauiApp.ViewModels;

/// <summary>
/// ViewModel for the Dashboard page showing live match monitoring
/// </summary>
public partial class DashboardViewModel : ObservableObject, IDisposable
{
    private readonly IBotApiService _botApiService;
    private readonly ISimpleMatchRepository _matchRepository;
    private System.Timers.Timer? _refreshTimer;
    private bool _isDisposed;

    [ObservableProperty]
    private BotStateModel _botState = new();

    [ObservableProperty]
    private MatchModel? _currentMatch;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private string _connectionStatus = "Disconnected";

    public DashboardViewModel(IBotApiService botApiService, ISimpleMatchRepository matchRepository)
    {
        _botApiService = botApiService;
        _matchRepository = matchRepository;

        // Don't start timer in constructor - start when page appears
        _refreshTimer = new System.Timers.Timer(2000);
        _refreshTimer.Elapsed += OnTimerElapsed;
    }

    [RelayCommand]
    private async Task PageAppearingAsync()
    {
        StartTimer();
        await LoadAsync();
    }

    [RelayCommand]
    private void PageDisappearing()
    {
        StopTimer();
        Dispose();
    }

    private async void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        await RefreshBotStateAsync();
    }

    public void StartTimer()
    {
        if (!_isDisposed)
        {
            _refreshTimer?.Start();
        }
    }

    public void StopTimer()
    {
        _refreshTimer?.Stop();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RefreshBotStateAsync();
        await LoadOngoingMatchAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            await RefreshBotStateAsync();
            await LoadOngoingMatchAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private async Task SendCommandAsync(string command)
    {
        try
        {
            await _botApiService.SendCommandAsync(command);
            await RefreshBotStateAsync();
        }
        catch (Exception ex)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlertAsync("Error", $"Failed to send command: {ex.Message}", "OK");
            }
        }
    }

    [RelayCommand]
    private async Task AttackAsync()
    {
        await SendCommandAsync("attack");
    }

    [RelayCommand]
    private async Task DefendAsync()
    {
        await SendCommandAsync("defend");
    }

    [RelayCommand]
    private async Task ExpandAsync()
    {
        await SendCommandAsync("expand");
    }

    [RelayCommand]
    private async Task BuildWorkersAsync()
    {
        await SendCommandAsync("build_workers");
    }

    [RelayCommand]
    private async Task BuildMilitaryAsync()
    {
        await SendCommandAsync("build_military");
    }

    private async Task RefreshBotStateAsync()
    {
        try
        {
            var state = await _botApiService.GetBotStatusAsync();
            if (state != null)
            {
                // Update properties on UI thread
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    BotState = state;
                    ConnectionStatus = state.InGame ? "In Game" : (state.IsRunning ? "Connected" : "Disconnected");
                });
            }
        }
        catch
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                ConnectionStatus = "Offline";
            });
        }
    }

    private async Task LoadOngoingMatchAsync()
    {
        try
        {
            // Get latest matches and find ongoing one
            var matches = await _matchRepository.GetMatchesAsync();
            CurrentMatch = matches.FirstOrDefault(m => m.Result == "Ongoing");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading ongoing match: {ex.Message}");
        }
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
