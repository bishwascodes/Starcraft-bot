namespace MauiApp.Services;

public class StrategyService
{
    private string _currentStrategy = Microsoft.Maui.Storage.Preferences.Get("DefaultStrategy", "Balanced");

    public string CurrentStrategy => _currentStrategy;

    public event Action<string>? StrategyChanged;

    public void SetStrategy(string strategy)
    {
        if (string.IsNullOrWhiteSpace(strategy)) return;
        _currentStrategy = strategy;
        Microsoft.Maui.Storage.Preferences.Set("DefaultStrategy", strategy);
        StrategyChanged?.Invoke(strategy);
    }
}
