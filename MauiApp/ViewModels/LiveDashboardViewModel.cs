using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Models;
using MauiApp.Services;

namespace MauiApp.ViewModels;

public partial class LiveDashboardViewModel : ObservableObject
{
    private readonly ISignalRService? _signalRService;

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private string _connectionStatus = "Disconnected";

    [ObservableProperty]
    private Color _connectionColor = Colors.Red;

    [ObservableProperty]
    private int _workerCount;

    [ObservableProperty]
    private int _militaryCount;

    [ObservableProperty]
    private int _minerals;

    [ObservableProperty]
    private int _gas;

    [ObservableProperty]
    private string _strategyMode = "-";

    [ObservableProperty]
    private string _supply = "0/0";

    [ObservableProperty]
    private int _frameCount;

    [ObservableProperty]
    private int _gameTimeSeconds;

    [ObservableProperty]
    private string _gameTime = "0:00";

    [ObservableProperty]
    private bool _hasExpanded;

    [ObservableProperty]
    private bool _enemyScouted;

    [ObservableProperty]
    private string _expandedText = "No";

    [ObservableProperty]
    private string _scoutedText = "No";

    public LiveDashboardViewModel(ISignalRService? signalRService)
    {
        if (signalRService == null)
        {
            System.Diagnostics.Debug.WriteLine("ERROR: SignalRService is NULL in LiveDashboardViewModel constructor!");
            // Create a dummy instance to prevent crashes
            return;
        }

        _signalRService = signalRService;

        try
        {
            _signalRService.GameStateReceived += OnGameStateReceived;
            _signalRService.ConnectionChanged += OnConnectionChanged;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ERROR subscribing to SignalR events: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ConnectAsync()
    {
        if (_signalRService == null)
        {
            System.Diagnostics.Debug.WriteLine("ERROR: Cannot connect - SignalRService is null");
            if (Application.Current?.MainPage != null)
            {
                await Application.Current.MainPage.DisplayAlert("Error", 
                    "SignalR service not initialized", "OK");
            }
            return;
        }

        try
        {
            await _signalRService.ConnectAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ERROR connecting: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");

            if (Application.Current?.MainPage != null)
            {
                await Application.Current.MainPage.DisplayAlert("Connection Error", 
                    $"Failed to connect to SignalR: {ex.Message}", "OK");
            }
        }
    }

    [RelayCommand]
    private async Task DisconnectAsync()
    {
        if (_signalRService == null)
        {
            return;
        }

        try
        {
            await _signalRService.DisconnectAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ERROR disconnecting: {ex.Message}");
            // Ignore disconnect errors
        }
    }

    private void OnGameStateReceived(object? sender, GameStateModel state)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            WorkerCount = state.WorkerCount;
            MilitaryCount = state.MilitaryCount;
            Minerals = state.Minerals;
            Gas = state.Gas;
            StrategyMode = state.StrategyMode;
            Supply = $"{state.SupplyUsed}/{state.SupplyTotal}";
            FrameCount = state.FrameCount;
            GameTimeSeconds = state.GameTimeSeconds;
            GameTime = FormatGameTime(state.GameTimeSeconds);
            HasExpanded = state.HasExpanded;
            EnemyScouted = state.EnemyScouted;
            ExpandedText = state.HasExpanded ? "Yes" : "No";
            ScoutedText = state.EnemyScouted ? "Yes" : "No";
        });
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            IsConnected = isConnected;
            ConnectionStatus = isConnected ? "Connected" : "Disconnected";
            ConnectionColor = isConnected ? Colors.Green : Colors.Red;
        });
    }

    private static string FormatGameTime(int seconds)
    {
        int minutes = seconds / 60;
        int secs = seconds % 60;
        return $"{minutes}:{secs:D2}";
    }
}
