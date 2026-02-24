namespace Web.Models;

/// <summary>
/// Represents a completed technology upgrade during a match
/// </summary>
public class TechUpgrade
{
    /// <summary>
    /// Unique identifier for the tech upgrade record
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// Associated match ID
    /// </summary>
    public int MatchId { get; set; }
    
    /// <summary>
    /// Name of the upgrade/research (e.g., "Protoss_Ground_Weapons", "Terran_Infantry_Armor")
    /// </summary>
    public string UpgradeName { get; set; } = string.Empty;
    
    /// <summary>
    /// When the upgrade/research was completed
    /// </summary>
    public DateTime CompletionTime { get; set; }
    
    /// <summary>
    /// Navigation property to the associated match
    /// </summary>
    public Match? Match { get; set; }
}
