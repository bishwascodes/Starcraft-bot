using System.Text.Json.Serialization;

namespace MauiApp.Models;

public class StrategyPerformanceModel
{
    [JsonPropertyName("strategy")]
    public string Strategy { get; set; } = string.Empty;

    [JsonPropertyName("totalMatches")]
    public int TotalMatches { get; set; }

    [JsonPropertyName("wins")]
    public int Wins { get; set; }

    [JsonPropertyName("losses")]
    public int Losses { get; set; }

    [JsonPropertyName("winRate")]
    public double WinRate { get; set; }

    [JsonPropertyName("avgWorkersAtPeak")]
    public double AvgWorkersAtPeak { get; set; }

    [JsonPropertyName("avgMilitaryAtPeak")]
    public double AvgMilitaryAtPeak { get; set; }

    [JsonPropertyName("avgMatchDurationSeconds")]
    public double AvgMatchDurationSeconds { get; set; }
}
