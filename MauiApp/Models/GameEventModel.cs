namespace MauiApp.Models;

public class GameEventModel
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    
    public string FormattedTime => Timestamp.ToLocalTime().ToString("HH:mm:ss");
    
    public Color EventColor => EventType.ToLower() switch
    {
        "expansion" => Color.FromArgb("#00ff41"),      // Bright green
        "attack" => Color.FromArgb("#ff3838"),         // Bright red
        "defense" => Color.FromArgb("#ff8c42"),        // Orange
        "scout" => Color.FromArgb("#3d5af1"),          // Blue
        "economy" => Color.FromArgb("#ffd700"),        // Gold
        "tech" => Color.FromArgb("#9d4edd"),           // Purple
        "upgrade" => Color.FromArgb("#b5179e"),        // Magenta
        "supply_blocked" => Color.FromArgb("#ff6b6b"), // Light red
        "milestone" => Color.FromArgb("#00d4ff"),      // Cyan
        _ => Color.FromArgb("#6c757d")                 // Gray
    };
}
