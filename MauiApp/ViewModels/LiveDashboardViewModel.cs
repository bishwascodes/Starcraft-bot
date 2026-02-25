using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Models;
using MauiApp.Services;
using System.Collections.ObjectModel;

namespace MauiApp.ViewModels;

public partial class LiveDashboardViewModel : ObservableObject, IDisposable
{
    private readonly ISignalRService _signalRService;
    private readonly IBotApiService _botApiService;
    private readonly ISimpleMatchRepository _match_repository;
    private readonly MauiApp.Services.StrategyService _strategyService;
    private bool _isDisposed;

    [ObservableProperty]
    private int _workerCount;

    [ObservableProperty]
    private int _militaryCount;

    [ObservableProperty]
    private int _minerals;

    [ObservableProperty]
    private int _gas;

    [ObservableProperty]
    private string _supply = "0 / 0";

    [ObservableProperty]
    private string _strategyMode = "Initializing";

    [ObservableProperty]
    private string _connectionStatus = "Disconnected";

    [ObservableProperty]
    private Color _connectionColor = Colors.Gray;

    [ObservableProperty]
    private MatchModel? _currentMatch;

    [ObservableProperty]
    private string _selectedStrategy = "Balanced";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private Color _statusColor = Colors.Gray;

    public ObservableCollection<string> Strategies { get; } = new()
    {
        "Aggressive",
        "Economic",
        "Defensive",
        "Balanced"
    };

    public LiveDashboardViewModel(
        ISignalRService signalRService,
        IBotApiService botApiService,
        ISimpleMatchRepository matchRepository,
        MauiApp.Services.StrategyService strategyService)
    {
        _signalRService = signalRService ?? throw new ArgumentNullException(nameof(signalRService));
        _botApiService = botApiService ?? throw new ArgumentNullException(nameof(botApiService));
        _match_repository = matchRepository ?? throw new ArgumentNullException(nameof(matchRepository));
        _strategyService = strategyService ?? throw new ArgumentNullException(nameof(strategyService));

        // Subscribe to SignalR events
        _signalRService.GameStateReceived += OnGameStateReceived;
        _signalRService.ConnectionChanged += OnConnectionChanged;

        // react to saved strategy changes
        // subscribe to StrategyService updates
        _strategyService.StrategyChanged += (s) => MainThread.BeginInvokeOnMainThread(() => StrategyMode = s);
        StrategyMode = _strategyService.CurrentStrategy;
    }

    [RelayCommand]
    private async Task PageAppearingAsync()
    {
        await ConnectAsync();
        await LoadOngoingMatchAsync();
    }

    [RelayCommand]
    private void PageDisappearing()
    {
        _ = DisconnectAsync();
    }

    [RelayCommand]
    private async Task ApplyStrategyAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        StatusMessage = "Applying strategy...";
        StatusColor = Colors.Orange;

        try
        {
            var success = await _botApiService.SetStrategyAsync(SelectedStrategy);

            if (success)
            {
                StatusMessage = $"Strategy changed to {SelectedStrategy}!";
                StatusColor = Colors.Green;
            }
            else
            {
                StatusMessage = "Failed to change strategy";
                StatusColor = Colors.Red;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            StatusColor = Colors.Red;
        }
        finally
        {
            IsBusy = false;
        }

        // Clear status message after 3 seconds
        await Task.Delay(3000);
        if (!IsBusy)
        {
            StatusMessage = "";
            StatusColor = Colors.Gray;
        }
    }

    private async Task ConnectAsync()
    {
        try
        {
            await _signalRService.ConnectAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ERROR connecting to SignalR: {ex.Message}");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                ConnectionStatus = "Connection Error";
                ConnectionColor = Colors.Red;
            });
        }
    }

    private async Task DisconnectAsync()
    {
        try
        {
            await _signalRService.DisconnectAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ERROR disconnecting from SignalR: {ex.Message}");
        }
    }

    private void OnGameStateReceived(object? sender, GameStateModel state)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            // Update all properties from game state
            WorkerCount = state.WorkerCount;
            MilitaryCount = state.MilitaryCount;
            Minerals = state.Minerals;
            Gas = state.Gas;
            StrategyMode = state.StrategyMode;
            Supply = $"{state.SupplyUsed} / {state.SupplyTotal}";

            // Update connection status
            if (state.FrameCount > 0)
            {
                ConnectionStatus = "In Game";
                ConnectionColor = Colors.Green;
            }
        });
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (isConnected)
            {
                ConnectionStatus = "Connected";
                ConnectionColor = Colors.Orange;
            }
            else
            {
                ConnectionStatus = "Disconnected";
                ConnectionColor = Colors.Red;
            }
        });
    }

    private async Task LoadOngoingMatchAsync()
    {
        try
        {
            var matches = await _match_repository.GetMatchesAsync();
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

        // Unsubscribe from SignalR events
        if (_signalRService != null)
        {
            _signalRService.GameStateReceived -= OnGameStateReceived;
            _signalRService.ConnectionChanged -= OnConnectionChanged;
        }
    }
}
