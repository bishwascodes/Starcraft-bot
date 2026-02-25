using System.Collections.ObjectModel;

namespace Test;

// Shared model and interface definitions for all tests
public class MatchModel
{
    public int Id { get; set; }
    public string Race { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int FinalWorkerCount { get; set; }
    public int FinalMilitaryCount { get; set; }
    public int FinalMinerals { get; set; }
    public int FinalGas { get; set; }
    public bool DidExpand { get; set; }
    public int UpgradesCompleted { get; set; }
    public int TotalMilitaryCreated { get; set; }
    public string? Strategy { get; set; }
    public int? DurationSeconds => EndTime.HasValue 
        ? (int)(EndTime.Value - StartTime).TotalSeconds 
        : null;
}

public class MatchStatisticsModel
{
    public int TotalMatches { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public int OngoingMatches { get; set; }
    public double WinRate { get; set; }
    /// <summary>WinRate expressed as a 0–1 fraction for ProgressBar binding.</summary>
    public double WinRateDecimal => WinRate / 100.0;
    public double AverageDurationSeconds { get; set; }
    public double ExpansionRate { get; set; }
    public double AverageUpgrades { get; set; }
    public double AverageFinalWorkers { get; set; }
    public double AverageFinalMilitary { get; set; }
    public int TotalMilitaryCreated { get; set; }
}

public interface IMatchApiService
{
    Task<List<MatchModel>> GetAllMatchesAsync();
    Task<MatchStatisticsModel> GetStatisticsAsync();
    Task<MatchModel?> UpdateMatchAsync(int id, UpdateMatchModel updateModel);
}

public interface IMatchCacheService
{
    Task<List<MatchModel>> GetCachedMatchesAsync();
    Task SaveMatchesCacheAsync(List<MatchModel> matches);
    Task<MatchStatisticsModel?> GetCachedStatisticsAsync();
    Task SaveStatisticsCacheAsync(MatchStatisticsModel statistics);
}

public interface IConnectivity
{
    NetworkAccess NetworkAccess { get; }
}

public enum NetworkAccess
{
    None,
    Internet
}

public interface ISimpleMatchRepository
{
    /// <summary>Simple overload – returns all matches, no filters.</summary>
    Task<List<MatchModel>> GetMatchesAsync(bool forceRefresh = false);
    /// <summary>Full overload – server-side filtering mirrors the real repository.</summary>
    Task<List<MatchModel>> GetMatchesAsync(bool forceRefresh, string? strategy, string? result, DateTime? from, DateTime? to, int limit);
    Task<MatchStatisticsModel> GetStatisticsAsync(bool forceRefresh = false);
    bool IsOnline { get; }
    DateTime? LastSyncTime { get; }
}

// Command pattern for ViewModels
public interface ICommand
{
    Task ExecuteAsync(object? parameter);
    void Execute(object? parameter);
}

public class RelayCommand : ICommand
{
    private readonly Func<Task> _execute;

    public RelayCommand(Func<Task> execute)
    {
        _execute = execute;
    }

    public async Task ExecuteAsync(object? parameter)
    {
        await _execute();
    }

    public void Execute(object? parameter)
    {
        _execute().GetAwaiter().GetResult();
    }
}
