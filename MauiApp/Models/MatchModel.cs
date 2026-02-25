using System.Text.Json.Serialization;

namespace MauiApp.Models;

/// <summary>
/// Local model for caching match data
/// </summary>
public class MatchModel
{
    [SQLite.PrimaryKey, SQLite.AutoIncrement]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("startTime")]
    public DateTime StartTime { get; set; }

    [JsonPropertyName("endTime")]
    public DateTime? EndTime { get; set; }

    [JsonPropertyName("finalWorkerCount")]
    public int FinalWorkerCount { get; set; }

    [JsonPropertyName("finalMilitaryCount")]
    public int FinalMilitaryCount { get; set; }

    [JsonPropertyName("finalMinerals")]
    public int FinalMinerals { get; set; }

    [JsonPropertyName("finalGas")]
    public int FinalGas { get; set; }

    [JsonPropertyName("didExpand")]
    public bool DidExpand { get; set; }

    [JsonPropertyName("upgradesCompleted")]
    public int UpgradesCompleted { get; set; }

    [JsonPropertyName("result")]
    public string Result { get; set; } = "Ongoing";

    [JsonPropertyName("totalMilitaryCreated")]
    public int TotalMilitaryCreated { get; set; }

    [JsonPropertyName("race")]
    public string? Race { get; set; }

    [JsonPropertyName("strategy")]
    public string? Strategy { get; set; }

    [JsonPropertyName("durationSeconds")]
    [SQLite.Ignore]
    public int? DurationSeconds => EndTime.HasValue 
        ? (int)(EndTime.Value - StartTime).TotalSeconds 
        : null;
}
