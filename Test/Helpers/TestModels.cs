namespace Test;

// Additional stub interfaces and models for testing MAUI ViewModels

public interface IEventApiService
{
    Task<List<GameEventModel>> GetEventsByMatchAsync(int matchId);
}

public interface ISignalRService
{
    event EventHandler<GameStateModel>? GameStateReceived;
    event EventHandler<bool>? ConnectionChanged;
    Task ConnectAsync();
    Task DisconnectAsync();
}

public interface IBotApiService
{
    Task<bool> SetStrategyAsync(string strategy);
}

public class GameEventModel
{
    public int Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public int MatchId { get; set; }
}

public class GameStateModel
{
    public int WorkerCount { get; set; }
    public int MilitaryCount { get; set; }
    public int Minerals { get; set; }
    public int Gas { get; set; }
    public string StrategyMode { get; set; } = string.Empty;
    public int SupplyUsed { get; set; }
    public int SupplyTotal { get; set; }
    public int FrameCount { get; set; }
    public int GameTimeSeconds { get; set; }
    public bool HasExpanded { get; set; }
    public bool EnemyScouted { get; set; }
}

public class UpdateMatchModel
{
    public int FinalWorkerCount { get; set; }
    public int FinalMilitaryCount { get; set; }
    public int FinalMinerals { get; set; }
    public int FinalGas { get; set; }
    public bool DidExpand { get; set; }
    public int UpgradesCompleted { get; set; }
    public string Result { get; set; } = string.Empty;
    public int TotalMilitaryCreated { get; set; }
}
