namespace Shared;

/// <summary>
/// Data class for passing final match statistics from bot to match recording service
/// </summary>
public class MatchEndData
{
    public int FinalWorkerCount { get; set; }
    public int FinalMilitaryCount { get; set; }
    public int FinalMinerals { get; set; }
    public int FinalGas { get; set; }
    public bool DidExpand { get; set; }
    public int UpgradesCompleted { get; set; }
    public string Result { get; set; } = string.Empty;
    public int TotalMilitaryCreated { get; set; }
    public string Strategy { get; set; } = string.Empty;
}
