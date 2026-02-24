namespace Web.Models;

/// <summary>
/// Represents a completed or ongoing Starcraft match with final statistics
/// </summary>
public class Match
{
    /// <summary>
    /// Unique identifier for the match
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// When the match started
    /// </summary>
    public DateTime StartTime { get; set; }
    
    /// <summary>
    /// When the match ended (null if ongoing)
    /// </summary>
    public DateTime? EndTime { get; set; }
    
    /// <summary>
    /// Final worker count at end of match
    /// </summary>
    public int FinalWorkerCount { get; set; }
    
    /// <summary>
    /// Final military unit count at end of match
    /// </summary>
    public int FinalMilitaryCount { get; set; }
    
    /// <summary>
    /// Final mineral count at end of match
    /// </summary>
    public int FinalMinerals { get; set; }
    
    /// <summary>
    /// Final gas count at end of match
    /// </summary>
    public int FinalGas { get; set; }
    
    /// <summary>
    /// Whether the bot successfully expanded to a second base
    /// </summary>
    public bool DidExpand { get; set; }
    
    /// <summary>
    /// Number of upgrades completed during the match
    /// </summary>
    public int UpgradesCompleted { get; set; }
    
    /// <summary>
    /// Match result: "Win", "Loss", or "Ongoing"
    /// </summary>
    public string Result { get; set; } = "Ongoing";

    /// <summary>
    /// Strategy used in this match (Aggressive, Economic, Defensive, Balanced, etc.)
    /// </summary>
    public string? Strategy { get; set; }
    
    /// <summary>
    /// Total military units created during the match
    /// </summary>
    public int TotalMilitaryCreated { get; set; }
    
    /// <summary>
    /// Race played in this match
    /// </summary>
    public string? Race { get; set; }
    
    /// <summary>
    /// Collection of game events for this match
    /// </summary>
    public ICollection<GameEvent> GameEvents { get; set; } = new List<GameEvent>();
    
    /// <summary>
    /// Match duration in seconds
    /// </summary>
    public int? DurationSeconds => EndTime.HasValue 
        ? (int)(EndTime.Value - StartTime).TotalSeconds 
        : null;
}
