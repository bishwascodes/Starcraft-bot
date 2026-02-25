using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Services;
using System.Collections.ObjectModel;

namespace MauiApp.ViewModels;

public partial class StrategyControlViewModel : ObservableObject
{
    private readonly IBotApiService _botApiService;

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

    public StrategyControlViewModel(IBotApiService botApiService)
    {
        _botApiService = botApiService;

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
}
