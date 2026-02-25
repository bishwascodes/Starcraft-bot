using System.Text.Json.Serialization;

namespace MauiApp.Models;

/// <summary>
/// Statistics aggregated from multiple matches
/// </summary>
public class MatchStatisticsModel
{
    [JsonPropertyName("totalMatches")]
    public int TotalMatches { get; set; }

    [JsonPropertyName("totalWins")]
    public int TotalWins { get; set; }

    [JsonPropertyName("totalLosses")]
    public int TotalLosses { get; set; }

    [JsonPropertyName("ongoingMatches")]
    public int OngoingMatches { get; set; }

    [JsonPropertyName("winRate")]
    public double WinRate { get; set; }

    [JsonPropertyName("averageDurationSeconds")]
    public double AverageDurationSeconds { get; set; }

    [JsonPropertyName("expansionRate")]
    public double ExpansionRate { get; set; }

    [JsonPropertyName("averageUpgrades")]
    public double AverageUpgrades { get; set; }

    [JsonPropertyName("averageFinalWorkers")]
    public double AverageFinalWorkers { get; set; }

    [JsonPropertyName("averageFinalMilitary")]
    public double AverageFinalMilitary { get; set; }

    [JsonPropertyName("totalMilitaryCreated")]
    public int TotalMilitaryCreated { get; set; }

    // Computed for ProgressBar (0.0 to 1.0)
    public double WinRateDecimal => WinRate / 100.0;
}
