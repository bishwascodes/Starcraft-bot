using SQLite;
using MauiApp.Models;

namespace MauiApp.Services;

/// <summary>
/// Local SQLite database service for caching match data
/// </summary>
public interface IMatchDatabaseService
{
    Task InitializeAsync();
    Task<List<MatchModel>> GetAllMatchesAsync();
    Task<MatchModel?> GetMatchByIdAsync(int id);
    Task<int> SaveMatchAsync(MatchModel match);
    Task<int> DeleteMatchAsync(MatchModel match);
    Task<int> DeleteAllMatchesAsync();
    Task<MatchStatisticsModel> GetStatisticsAsync();
}

public class MatchDatabaseService : IMatchDatabaseService
{
    private SQLiteAsyncConnection? _database;
    private readonly string _dbPath;

    public MatchDatabaseService()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "starcraft_matches.db3");
    }

    public async Task InitializeAsync()
    {
        if (_database is not null)
            return;

        _database = new SQLiteAsyncConnection(_dbPath);
        await _database.CreateTableAsync<MatchModel>();
    }

    public async Task<List<MatchModel>> GetAllMatchesAsync()
    {
        await InitializeAsync();
        return await _database!.Table<MatchModel>()
            .OrderByDescending(m => m.StartTime)
            .ToListAsync();
    }

    public async Task<MatchModel?> GetMatchByIdAsync(int id)
    {
        await InitializeAsync();
        return await _database!.Table<MatchModel>()
            .Where(m => m.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<int> SaveMatchAsync(MatchModel match)
    {
        await InitializeAsync();
        
        if (match.Id != 0)
        {
            return await _database!.UpdateAsync(match);
        }
        else
        {
            return await _database!.InsertAsync(match);
        }
    }

    public async Task<int> DeleteMatchAsync(MatchModel match)
    {
        await InitializeAsync();
        return await _database!.DeleteAsync(match);
    }

    public async Task<int> DeleteAllMatchesAsync()
    {
        await InitializeAsync();
        return await _database!.DeleteAllAsync<MatchModel>();
    }

    public async Task<MatchStatisticsModel> GetStatisticsAsync()
    {
        await InitializeAsync();
        var matches = await GetAllMatchesAsync();
        
        var completedMatches = matches.Where(m => m.Result != "Ongoing").ToList();
        var wins = completedMatches.Count(m => m.Result == "Win");
        var losses = completedMatches.Count(m => m.Result == "Loss");

        return new MatchStatisticsModel
        {
            TotalMatches = matches.Count,
            TotalWins = wins,
            TotalLosses = losses,
            OngoingMatches = matches.Count(m => m.Result == "Ongoing"),
            WinRate = completedMatches.Count > 0 ? (double)wins / completedMatches.Count * 100 : 0,
            AverageDurationSeconds = completedMatches.Count > 0
                ? completedMatches.Where(m => m.DurationSeconds.HasValue)
                    .Average(m => m.DurationSeconds!.Value)
                : 0,
            ExpansionRate = matches.Count > 0 
                ? (double)matches.Count(m => m.DidExpand) / matches.Count * 100 
                : 0,
            AverageUpgrades = matches.Count > 0 
                ? matches.Average(m => m.UpgradesCompleted) 
                : 0,
            AverageFinalWorkers = completedMatches.Count > 0 
                ? completedMatches.Average(m => m.FinalWorkerCount) 
                : 0,
            AverageFinalMilitary = completedMatches.Count > 0 
                ? completedMatches.Average(m => m.FinalMilitaryCount) 
                : 0,
            TotalMilitaryCreated = matches.Sum(m => m.TotalMilitaryCreated)
        };
    }
}
