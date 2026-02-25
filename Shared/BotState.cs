namespace Shared;

public class BotState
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

    // Scouting System
    public bool ScoutSent { get; set; }
    public bool EnemyLocationDiscovered { get; set; }
    public string? EnemyBaseLocation { get; set; }

    // Supply Management
    public bool IsSupplyBlocked { get; set; }
    public int SupplyBlockedFrames { get; set; }
    public int SupplyBlockedSeconds { get; set; }

    // Strategic Mode
    public string CurrentStrategy { get; set; } = "Balanced";

    // Live Game Status
    public int CurrentFrame { get; set; }
    public int GameTimeSeconds { get; set; }

    // Auto-play control
    public bool AutoPlayEnabled { get; set; } = true;
}
