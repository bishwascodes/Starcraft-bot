namespace Web.DTOs;

/// <summary>
/// Real-time game state for SignalR broadcasting
/// </summary>
public class GameStateDto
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

/// <summary>
/// DTO for game events
/// </summary>
public class GameEventDto
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// DTO for setting bot strategy
/// </summary>
public class SetStrategyDto
{
    public string Strategy { get; set; } = string.Empty;
}

/// <summary>
/// DTO for bot live status
/// </summary>
public class BotStatusDto
{
    public bool IsConnected { get; set; }
    public int CurrentFrame { get; set; }
    public int GameTimeSeconds { get; set; }
    public bool InGame { get; set; }
    public string CurrentStrategy { get; set; } = string.Empty;
}
