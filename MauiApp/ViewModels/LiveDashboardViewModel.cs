using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Models;
using MauiApp.Services;

namespace MauiApp.ViewModels;

public partial class LiveDashboardViewModel : ObservableObject, IDisposable
{
    private readonly ISignalRService _signalRService;
    private readonly IBotApiService _botApiService;
    private readonly ISimpleMatchRepository _matchRepository;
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

    public LiveDashboardViewModel(
        ISignalRService signalRService,
        IBotApiService botApiService,
        ISimpleMatchRepository matchRepository)
    {
        _signalRService = signalRService ?? throw new ArgumentNullException(nameof(signalRService));
        _botApiService = botApiService ?? throw new ArgumentNullException(nameof(botApiService));
        _matchRepository = matchRepository ?? throw new ArgumentNullException(nameof(matchRepository));

        // Subscribe to SignalR events
        _signalRService.GameStateReceived += OnGameStateReceived;
        _signalRService.ConnectionChanged += OnConnectionChanged;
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

    private async Task SendCommandAsync(string command)
    {
        try
        {
            await _botApiService.SendCommandAsync(command);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"Failed to send command: {ex.Message}", "OK");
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

        // Unsubscribe from SignalR events
        if (_signalRService != null)
        {
            _signalRService.GameStateReceived -= OnGameStateReceived;
            _signalRService.ConnectionChanged -= OnConnectionChanged;
        }
    }
}
