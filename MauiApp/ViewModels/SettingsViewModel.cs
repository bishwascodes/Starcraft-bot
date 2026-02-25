using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Storage;
using System.Collections.ObjectModel;

namespace MauiApp.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private const string StrategyPrefKey = "DefaultStrategy";

    [ObservableProperty]
    private ObservableCollection<string> strategies = new() { "Aggressive", "Economic", "Defensive", "Balanced" };

    [ObservableProperty]
    private string selectedStrategy = "Balanced";

    [ObservableProperty]
    private string statusMessage = string.Empty;

    public SettingsViewModel()
    {
        // Load saved preference
        SelectedStrategy = Preferences.Get(StrategyPrefKey, "Balanced");
    }

    [RelayCommand]
    private void Save()
    {
        Preferences.Set(StrategyPrefKey, SelectedStrategy);
        StatusMessage = $"Saved: {SelectedStrategy} as default strategy.";
    }
}
