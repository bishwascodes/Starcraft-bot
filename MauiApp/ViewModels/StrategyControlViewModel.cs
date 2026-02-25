using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Services;
using System.Collections.ObjectModel;

namespace MauiApp.ViewModels;

public partial class StrategyControlViewModel : ObservableObject
{
    private readonly IBotApiService _botApiService;
    private readonly StrategyService _strategyService;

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

    public StrategyControlViewModel(IBotApiService botApiService, StrategyService strategyService)
    {
        _botApiService = botApiService;
        _strategyService = strategyService;

        // Pre-select default strategy from Preferences if available
        var defaultStrategy = Microsoft.Maui.Storage.Preferences.Get("DefaultStrategy", "Balanced");
        if (!string.IsNullOrWhiteSpace(defaultStrategy) && Strategies.Contains(defaultStrategy))
            SelectedStrategy = defaultStrategy;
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
            // Persist & broadcast immediately via StrategyService (updates LiveDashboard etc.)
            _strategyService.SetStrategy(SelectedStrategy);

            var success = await _botApiService.SetStrategyAsync(SelectedStrategy);

            if (success)
            {
                StatusMessage = $"Strategy changed to {SelectedStrategy}!";
                StatusColor = Colors.Green;
            }
            else
            {
                StatusMessage = "Saved. Bot not running – will apply on next game start.";
                StatusColor = Colors.Orange;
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
}
