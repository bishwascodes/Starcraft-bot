using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Models;
using MauiApp.Services;
using System.Timers;

namespace MauiApp.ViewModels;

public partial class LiveDashboardViewModel : ObservableObject, IDisposable
{
    private readonly ISignalRService? _signalRService;
    private readonly IMatchApiService? _matchApiService;
    private System.Timers.Timer? _gameCheckTimer;
    private bool _hasActiveGame;

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private string _connectionStatus = "Waiting for game...";

    [ObservableProperty]
    private Color _connectionColor = Colors.Gray;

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

    public LiveDashboardViewModel(ISignalRService? signalRService, IMatchApiService? matchApiService)
    {
        _matchApiService = matchApiService;
        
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
    public async Task PageAppearingAsync()
    {
        // Always connect when page appears
        await ConnectAsync();
        StartGameMonitoring();
    }

    [RelayCommand]
    public async Task PageDisappearingAsync()
    {
        StopGameMonitoring();
        await DisconnectAsync();
        
        // Reset to initial state
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ConnectionStatus = "Waiting for game...";
            ConnectionColor = Colors.Gray;
            IsConnected = false;
            _hasActiveGame = false;
            _lastReceivedFrame = 0;
        });
        
        // Dispose to clean up event subscriptions
        Dispose();
    }

    private int _lastReceivedFrame = 0;

    private async Task CheckGameStatusAsync()
    {
        if (_matchApiService == null)
        {
            return;
        }

        try
        {
            var ongoingMatch = await _matchApiService.GetOngoingMatchAsync();
            bool hasActiveGame = ongoingMatch != null;

            if (hasActiveGame != _hasActiveGame)
            {
                _hasActiveGame = hasActiveGame;
                System.Diagnostics.Debug.WriteLine($"Game status changed: {(_hasActiveGame ? "Active" : "Ended")}");
                
                if (!_hasActiveGame)
                {
                    // Game ended - update status
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (ConnectionStatus != "Waiting for game...")
                        {
                            ConnectionStatus = "Waiting for game...";
                            ConnectionColor = Colors.Gray;
                        }
                    });
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ERROR checking game status: {ex.Message}");
        }
    }

    private void StartGameMonitoring()
    {
        if (_gameCheckTimer == null)
        {
            _gameCheckTimer = new System.Timers.Timer(3000); // Check every 3 seconds
            _gameCheckTimer.Elapsed += OnTimerElapsed;
            _gameCheckTimer.AutoReset = true;
        }
        _gameCheckTimer.Start();
    }

    private async void OnTimerElapsed(object? sender, ElapsedEventArgs e)
    {
        await CheckGameStatusAsync();
    }

    private void StopGameMonitoring()
    {
        if (_gameCheckTimer != null)
        {
            _gameCheckTimer.Stop();
            _gameCheckTimer.Elapsed -= OnTimerElapsed;
            _gameCheckTimer.Dispose();
            _gameCheckTimer = null;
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
            // Update all game state properties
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

            // Detect if game is actively running based on frame updates
            if (state.FrameCount > _lastReceivedFrame)
            {
                _lastReceivedFrame = state.FrameCount;
                _hasActiveGame = true;
                
                // Update status to show active game
                if (ConnectionStatus != "Connected - Game Active")
                {
                    ConnectionStatus = "Connected - Game Active";
                    ConnectionColor = Colors.Green;
                }
            }
            else if (state.FrameCount == 0 || (state.FrameCount == _lastReceivedFrame && _lastReceivedFrame > 0))
            {
                // Frame count stopped increasing or is zero - game might have ended
                if (_hasActiveGame)
                {
                    _hasActiveGame = false;
                    ConnectionStatus = "Waiting for game...";
                    ConnectionColor = Colors.Gray;
                }
            }
        });
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            IsConnected = isConnected;
            
            if (isConnected)
            {
                // Just connected - wait for data to determine game state
                if (!_hasActiveGame)
                {
                    ConnectionStatus = "Connected - Waiting for game data...";
                    ConnectionColor = Colors.Orange;
                }
                else
                {
                    ConnectionStatus = "Connected - Game Active";
                    ConnectionColor = Colors.Green;
                }
            }
            else
            {
                // Disconnected
                ConnectionStatus = "Connection lost - Reconnecting...";
                ConnectionColor = Colors.Red;
            }
        });
    }

    private static string FormatGameTime(int seconds)
    {
        int minutes = seconds / 60;
        int secs = seconds % 60;
        return $"{minutes}:{secs:D2}";
    }

    public void Dispose()
    {
        // Unsubscribe from SignalR events to prevent memory leaks
        if (_signalRService != null)
        {
            _signalRService.GameStateReceived -= OnGameStateReceived;
            _signalRService.ConnectionChanged -= OnConnectionChanged;
        }

        // Stop and dispose timer
        StopGameMonitoring();
    }
}
