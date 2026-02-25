using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MauiApp.Models;
using MauiApp.Services;

namespace MauiApp.ViewModels;

public class BotDashboardViewModel : INotifyPropertyChanged
{
    private readonly IBotApiService _botApiService;
    private BotStateModel _botState;
    private bool _isRefreshing;
    private string _statusMessage = string.Empty;
    private System.Threading.Timer? _refreshTimer;

    public BotDashboardViewModel(IBotApiService botApiService)
    {
        _botApiService = botApiService;
        _botState = new BotStateModel();

        // Commands
        RefreshCommand = new Command(async () => await RefreshBotStateAsync());
        AttackCommand = new Command(async () => await SendCommandAsync("attack"), () => InGame);
        DefendCommand = new Command(async () => await SendCommandAsync("defend"), () => InGame);
        RetreatCommand = new Command(async () => await SendCommandAsync("retreat"), () => InGame);
        EmergencyDefenseCommand = new Command(async () => await SendCommandAsync("emergency_defense"), () => InGame);
        ExpandCommand = new Command(async () => await SendCommandAsync("expand"), () => InGame);

        // Economy Commands
        BuildWorkersCommand = new Command(async () => await SendCommandAsync("build_workers"), () => InGame);
        BuildMilitaryCommand = new Command(async () => await SendCommandAsync("build_military"), () => InGame);
        BuildSupplyCommand = new Command(async () => await SendCommandAsync("build_supply"), () => InGame);
        BuildProductionCommand = new Command(async () => await SendCommandAsync("build_production"), () => InGame);
        BuildDefenseCommand = new Command(async () => await SendCommandAsync("build_defense"), () => InGame);
        BuildAirCommand = new Command(async () => await SendCommandAsync("build_air"), () => InGame);

        // Strategy Commands
        AllInCommand = new Command(async () => await SendCommandAsync("all_in"), () => InGame);
        AirBombCommand = new Command(async () => await SendCommandAsync("air_bomb"), () => InGame);
        ScoutCommand = new Command(async () => await SendCommandAsync("scout"), () => InGame);

        // Speed Commands
        SpeedFastestCommand = new Command(async () => await SetSpeedAsync("fastest"), () => InGame);
        SpeedFastCommand = new Command(async () => await SetSpeedAsync("fast"), () => InGame);
        SpeedNormalCommand = new Command(async () => await SetSpeedAsync("normal"), () => InGame);

        ToggleAutoRefreshCommand = new Command(ToggleAutoRefresh);
        ToggleAutoPlayCommand = new Command(async () => await ToggleAutoPlayAsync());

        // Lifecycle Commands
        PageAppearingCommand = new Command(OnPageAppearing);
        PageDisappearingCommand = new Command(OnPageDisappearing);
    }

    private void OnPageAppearing()
    {
        StartAutoRefresh();
    }

    private void OnPageDisappearing()
    {
        StopAutoRefresh();
    }

    private void StopAutoRefresh()
    {
        _refreshTimer?.Dispose();
        _refreshTimer = null;
    }

    // Properties
    public bool IsRunning
    {
        get => _botState.IsRunning;
        set
        {
            if (_botState.IsRunning != value)
            {
                _botState.IsRunning = value;
                OnPropertyChanged();
            }
        }
    }

    public bool InGame
    {
        get => _botState.InGame;
        set
        {
            if (_botState.InGame != value)
            {
                _botState.InGame = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(GameStatusText));
                ((Command)AttackCommand).ChangeCanExecute();
                ((Command)DefendCommand).ChangeCanExecute();
                ((Command)RetreatCommand).ChangeCanExecute();
                ((Command)EmergencyDefenseCommand).ChangeCanExecute();
                ((Command)ExpandCommand).ChangeCanExecute();
                ((Command)BuildWorkersCommand).ChangeCanExecute();
                ((Command)BuildMilitaryCommand).ChangeCanExecute();
                ((Command)BuildSupplyCommand).ChangeCanExecute();
                ((Command)BuildProductionCommand).ChangeCanExecute();
                ((Command)BuildDefenseCommand).ChangeCanExecute();
                ((Command)BuildAirCommand).ChangeCanExecute();
                ((Command)AllInCommand).ChangeCanExecute();
                ((Command)AirBombCommand).ChangeCanExecute();
                ((Command)ScoutCommand).ChangeCanExecute();
                ((Command)SpeedFastestCommand).ChangeCanExecute();
                ((Command)SpeedFastCommand).ChangeCanExecute();
                ((Command)SpeedNormalCommand).ChangeCanExecute();
            }
        }
    }

    public bool IsAutoPlayEnabled
    {
        get => _botState.AutoPlayEnabled;
        set
        {
            if (_botState.AutoPlayEnabled != value)
            {
                _botState.AutoPlayEnabled = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AutoPlayStatusText));
                OnPropertyChanged(nameof(AutoPlayStatusColor));
                OnPropertyChanged(nameof(ToggleAutoPlayButtonText));
            }
        }
    }

    public string AutoPlayStatusText => IsAutoPlayEnabled ? "Auto-Play: ON" : "Auto-Play: OFF — Manual Control Active";
    public Color AutoPlayStatusColor => IsAutoPlayEnabled ? Colors.Green : Colors.Orange;
    public string ToggleAutoPlayButtonText => IsAutoPlayEnabled ? "Disable Auto-Play" : "Enable Auto-Play";

    public int WorkerCount
    {
        get => _botState.WorkerCount;
        set
        {
            if (_botState.WorkerCount != value)
            {
                _botState.WorkerCount = value;
                OnPropertyChanged();
            }
        }
    }

    public int MilitaryCount
    {
        get => _botState.MilitaryCount;
        set
        {
            if (_botState.MilitaryCount != value)
            {
                _botState.MilitaryCount = value;
                OnPropertyChanged();
            }
        }
    }

    public int Minerals
    {
        get => _botState.Minerals;
        set
        {
            if (_botState.Minerals != value)
            {
                _botState.Minerals = value;
                OnPropertyChanged();
            }
        }
    }

    public int Gas
    {
        get => _botState.Gas;
        set
        {
            if (_botState.Gas != value)
            {
                _botState.Gas = value;
                OnPropertyChanged();
            }
        }
    }

    public int SupplyUsed
    {
        get => _botState.SupplyUsed;
        set
        {
            if (_botState.SupplyUsed != value)
            {
                _botState.SupplyUsed = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SupplyText));
            }
        }
    }

    public int SupplyTotal
    {
        get => _botState.SupplyTotal;
        set
        {
            if (_botState.SupplyTotal != value)
            {
                _botState.SupplyTotal = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SupplyText));
            }
        }
    }

    public string BotMode
    {
        get => _botState.BotMode;
        set
        {
            if (_botState.BotMode != value)
            {
                _botState.BotMode = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set
        {
            if (_isRefreshing != value)
            {
                _isRefreshing = value;
                OnPropertyChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }
    }

    // Computed Properties
    public string GameStatusText => InGame ? "In Game" : "Not In Game";
    public string SupplyText => $"{SupplyUsed / 2} / {SupplyTotal / 2}";

    // Commands
    public ICommand RefreshCommand { get; }
    public ICommand AttackCommand { get; }
    public ICommand DefendCommand { get; }
    public ICommand RetreatCommand { get; }
    public ICommand EmergencyDefenseCommand { get; }
    public ICommand ExpandCommand { get; }

    // Economy Commands
    public ICommand BuildWorkersCommand { get; }
    public ICommand BuildMilitaryCommand { get; }
    public ICommand BuildSupplyCommand { get; }
    public ICommand BuildProductionCommand { get; }
    public ICommand BuildDefenseCommand { get; }
    public ICommand BuildAirCommand { get; }

    // Strategy Commands
    public ICommand AllInCommand { get; }
    public ICommand AirBombCommand { get; }
    public ICommand ScoutCommand { get; }

    // Speed Commands
    public ICommand SpeedFastestCommand { get; }
    public ICommand SpeedFastCommand { get; }
    public ICommand SpeedNormalCommand { get; }

    public ICommand ToggleAutoRefreshCommand { get; }
    public ICommand ToggleAutoPlayCommand { get; }

    // Lifecycle Commands
    public ICommand PageAppearingCommand { get; }
    public ICommand PageDisappearingCommand { get; }

    // Methods
    private async Task RefreshBotStateAsync()
    {
        IsRefreshing = true;
        try
        {
            var state = await _botApiService.GetBotStatusAsync();
            if (state != null)
            {
                IsRunning = state.IsRunning;
                InGame = state.InGame;
                WorkerCount = state.WorkerCount;
                MilitaryCount = state.MilitaryCount;
                Minerals = state.Minerals;
                Gas = state.Gas;
                SupplyUsed = state.SupplyUsed;
                SupplyTotal = state.SupplyTotal;
                BotMode = state.BotMode;
                IsAutoPlayEnabled = state.AutoPlayEnabled;
                StatusMessage = "Updated successfully";
            }
            else
            {
                StatusMessage = "Failed to fetch bot state";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task SendCommandAsync(string command)
    {
        StatusMessage = $"Sending {command} command...";
        var success = await _botApiService.SendCommandAsync(command);
        if (success)
        {
            StatusMessage = $"Command '{command}' sent successfully";
            await RefreshBotStateAsync();
        }
        else
        {
            StatusMessage = $"Failed to send '{command}' command";
        }
    }

    private async Task SetSpeedAsync(string speed)
    {
        StatusMessage = $"Setting speed to {speed}...";
        var success = await _botApiService.SetSpeedAsync(speed);
        if (success)
        {
            StatusMessage = $"Speed set to {speed}";
            await RefreshBotStateAsync();
        }
        else
        {
            StatusMessage = $"Failed to set speed to {speed}";
        }
    }

    private async Task ToggleAutoPlayAsync()
    {
        var newValue = !IsAutoPlayEnabled;
        StatusMessage = newValue ? "Enabling auto-play..." : "Disabling auto-play...";
        var success = await _botApiService.SetAutoPlayAsync(newValue);
        if (success)
        {
            IsAutoPlayEnabled = newValue;
            StatusMessage = newValue
                ? "Auto-play enabled — bot AI is now running"
                : "Auto-play disabled — manual control active";
        }
        else
        {
            StatusMessage = "Failed to change auto-play mode";
        }
    }

    private void StartAutoRefresh()
    {
        _refreshTimer = new System.Threading.Timer(
            async _ => 
            {
                await MainThread.InvokeOnMainThreadAsync(async () => await RefreshBotStateAsync());
            },
            null,
            TimeSpan.Zero,
            TimeSpan.FromSeconds(2));
    }

    private void ToggleAutoRefresh()
    {
        if (_refreshTimer != null)
        {
            StopAutoRefresh();
            StatusMessage = "Auto-refresh stopped";
        }
        else
        {
            StartAutoRefresh();
            StatusMessage = "Auto-refresh started";
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}