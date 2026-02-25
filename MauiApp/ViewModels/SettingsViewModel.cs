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

    private static readonly Dictionary<string, string> StrategyDescriptions = new()
    {
        ["Aggressive"] = "⚔️  AGGRESSIVE — Rush the enemy with tiny waves of 6 units. Hard cap of 14 workers. Builds barracks fast, attacks constantly, never expands, fights to near-death before retreating.",
        ["Economic"]   = "💰  ECONOMIC — Max out 45 workers and expand at 12 workers. Military stays home until army reaches 35 units. Researches upgrades early and attacks only when overwhelming.",
        ["Defensive"]  = "🛡️  DEFENSIVE — Build up to 8 static defenses (cannons/bunkers/sunken). Military never leaves the base. Counter-attacks enemies that approach but never proactively pushes.",
        ["Balanced"]   = "⚖️  BALANCED — Standard 15-unit attack waves with rally phase. 24 workers, 3 defensive buildings. Expands after building a defensive army."
    };

    [ObservableProperty]
    private ObservableCollection<string> strategies = new() { "Aggressive", "Economic", "Defensive", "Balanced" };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedStrategyDescription))]
    private string selectedStrategy = "Balanced";

    [ObservableProperty]
    private string statusMessage = string.Empty;

    public string SelectedStrategyDescription =>
        StrategyDescriptions.TryGetValue(SelectedStrategy, out var desc) ? desc : string.Empty;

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
