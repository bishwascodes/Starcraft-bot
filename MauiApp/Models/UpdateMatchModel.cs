namespace MauiApp.Models;

/// <summary>
/// Model for updating match results and statistics
/// </summary>
public class UpdateMatchModel
{
    public int FinalWorkerCount { get; set; }
    public int FinalMilitaryCount { get; set; }
    public int FinalMinerals { get; set; }
    public int FinalGas { get; set; }
    public bool DidExpand { get; set; }
    public int UpgradesCompleted { get; set; }
    public string Result { get; set; } = string.Empty;
    public int TotalMilitaryCreated { get; set; }
}
