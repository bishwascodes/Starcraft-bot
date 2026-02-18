namespace MauiApp.Models;

public class GameStateModel
{
    public int WorkerCount { get; set; }
    public int MilitaryCount { get; set; }
    public int Minerals { get; set; }
    public int Gas { get; set; }
    public string StrategyMode { get; set; } = "Balanced";
    public int SupplyUsed { get; set; }
    public int SupplyTotal { get; set; }
    public bool HasExpanded { get; set; }
    public bool EnemyScouted { get; set; }
    public int FrameCount { get; set; }
    public int GameTimeSeconds { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
