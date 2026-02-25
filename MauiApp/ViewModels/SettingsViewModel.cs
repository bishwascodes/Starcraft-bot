using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Services;
using Microsoft.Maui.Storage;
using System.Collections.ObjectModel;

namespace MauiApp.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private const string StrategyPrefKey = "DefaultStrategy";

    private readonly StrategyService _strategyService;
    private readonly IBotApiService _botApiService;

    [ObservableProperty]
    private ObservableCollection<string> strategies = new() { "Aggressive", "Economic", "Defensive", "Balanced" };

    [ObservableProperty]
    private string selectedStrategy = "Balanced";

    [ObservableProperty]
    private string statusMessage = string.Empty;

    public SettingsViewModel(StrategyService strategyService, IBotApiService botApiService)
    {
        _strategyService = strategyService;
        _botApiService = botApiService;

        // Load saved preference
        SelectedStrategy = Preferences.Get(StrategyPrefKey, "Balanced");
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        // Persist, fire StrategyChanged event (updates LiveDashboard), and apply to running bot
        _strategyService.SetStrategy(SelectedStrategy);
        _ = _botApiService.SetStrategyAsync(SelectedStrategy);
        StatusMessage = $"✓ {SelectedStrategy} saved and applied.";

        await Task.Delay(3000);
        StatusMessage = string.Empty;
    }
}
