namespace Web.Models;

/// <summary>
/// Represents significant in-game events during a match
/// </summary>
public class GameEvent
{
    /// <summary>
    /// Unique identifier for the event
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// Associated match ID
    /// </summary>
    public int MatchId { get; set; }
    
    /// <summary>
    /// When the event occurred
    /// </summary>
    public DateTime Timestamp { get; set; }
    
    /// <summary>
    /// Type of event: "expansion", "upgrade", "scout", "attack", "supply_blocked"
    /// </summary>
    public string EventType { get; set; } = string.Empty;
    
    /// <summary>
    /// Detailed description of the event
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Navigation property to the associated match
    /// </summary>
    public Match? Match { get; set; }
}
