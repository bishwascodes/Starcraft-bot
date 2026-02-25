namespace MauiApp.Models;

public class BotStateModel
{
    public bool IsRunning { get; set; }
    public bool InGame { get; set; }
    public int WorkerCount { get; set; }
    public int MilitaryCount { get; set; }
    public int Minerals { get; set; }
    public int Gas { get; set; }
    public int SupplyUsed { get; set; }
    public int SupplyTotal { get; set; }
    public string BotMode { get; set; } = "Idle";
    public bool AutoPlayEnabled { get; set; } = true;
}
