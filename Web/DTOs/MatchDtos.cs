namespace Web.DTOs;

/// <summary>
/// Data transfer object for match information
/// </summary>
public class MatchDto
{
    public int Id { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int FinalWorkerCount { get; set; }
    public int FinalMilitaryCount { get; set; }
    public int FinalMinerals { get; set; }
    public int FinalGas { get; set; }
    public bool DidExpand { get; set; }
    public int UpgradesCompleted { get; set; }
    public string Result { get; set; } = string.Empty;
    public int TotalMilitaryCreated { get; set; }
    public string? Race { get; set; }
    public string? Strategy { get; set; } = "Defensive";
    public int? DurationSeconds { get; set; }
}

/// <summary>
/// Request DTO for creating a new match
/// </summary>
public class CreateMatchDto
{
    public string? Race { get; set; }
    public string? Strategy { get; set; } = "Defensive";
}

/// <summary>
/// Request DTO for updating match results
/// </summary>
public class UpdateMatchDto
{
    public int FinalWorkerCount { get; set; }
    public int FinalMilitaryCount { get; set; }
    public int FinalMinerals { get; set; }
    public int FinalGas { get; set; }
    public bool DidExpand { get; set; }
    public int UpgradesCompleted { get; set; }
    public string Result { get; set; } = string.Empty;
    public int TotalMilitaryCreated { get; set; }
    public string? Strategy { get; set; } = "Defensive";
}

/// <summary>
/// Aggregate statistics across all matches
/// </summary>
public class MatchStatisticsDto
{
    public int TotalMatches { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public int OngoingMatches { get; set; }
    public double WinRate { get; set; }
    public double AverageDurationSeconds { get; set; }
    public double ExpansionRate { get; set; }
    public double AverageUpgrades { get; set; }
    public double AverageFinalWorkers { get; set; }
    public double AverageFinalMilitary { get; set; }
    public int TotalMilitaryCreated { get; set; }
    public MatchDto? MostRecentMatch { get; set; }
    public MatchDto? LongestMatch { get; set; }
}
