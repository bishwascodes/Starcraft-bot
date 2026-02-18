using Microsoft.EntityFrameworkCore;
using Web.Data;
using Web.Models;

namespace Web.Repositories;

/// <summary>
/// Repository implementation for Match data access using Entity Framework Core
/// </summary>
public class MatchRepository : IMatchRepository
{
    private readonly StarcraftDbContext _context;
    private readonly ILogger<MatchRepository> _logger;

    public MatchRepository(StarcraftDbContext context, ILogger<MatchRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<Match>> GetAllMatchesAsync()
    {
        _logger.LogInformation("Retrieving all matches");
        return await _context.Matches
            .OrderByDescending(m => m.StartTime)
            .ToListAsync();
    }

    public async Task<Match?> GetMatchByIdAsync(int id)
    {
        _logger.LogInformation("Retrieving match with ID: {MatchId}", id);
        return await _context.Matches.FindAsync(id);
    }

    public async Task<Match> CreateMatchAsync(Match match)
    {
        _logger.LogInformation("Creating new match starting at {StartTime}", match.StartTime);
        
        match.StartTime = DateTime.UtcNow;
        match.Result = "Ongoing";
        
        _context.Matches.Add(match);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Match created with ID: {MatchId}", match.Id);
        return match;
    }

    public async Task<Match?> UpdateMatchAsync(int id, Match match)
    {
        _logger.LogInformation("Updating match with ID: {MatchId}", id);
        
        var existingMatch = await _context.Matches.FindAsync(id);
        if (existingMatch == null)
        {
            _logger.LogWarning("Match with ID {MatchId} not found", id);
            return null;
        }

        existingMatch.EndTime = DateTime.UtcNow;
        existingMatch.FinalWorkerCount = match.FinalWorkerCount;
        existingMatch.FinalMilitaryCount = match.FinalMilitaryCount;
        existingMatch.FinalMinerals = match.FinalMinerals;
        existingMatch.FinalGas = match.FinalGas;
        existingMatch.DidExpand = match.DidExpand;
        existingMatch.UpgradesCompleted = match.UpgradesCompleted;
        existingMatch.Result = match.Result;
        existingMatch.TotalMilitaryCreated = match.TotalMilitaryCreated;

        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Match {MatchId} updated with result: {Result}", id, match.Result);
        return existingMatch;
    }

    public async Task<bool> DeleteMatchAsync(int id)
    {
        _logger.LogInformation("Deleting match with ID: {MatchId}", id);
        
        var match = await _context.Matches.FindAsync(id);
        if (match == null)
        {
            _logger.LogWarning("Match with ID {MatchId} not found", id);
            return false;
        }

        _context.Matches.Remove(match);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Match {MatchId} deleted successfully", id);
        return true;
    }

    public async Task<int> GetTotalMatchesAsync()
    {
        return await _context.Matches.CountAsync();
    }

    public async Task<IEnumerable<Match>> GetMatchesByResultAsync(string result)
    {
        _logger.LogInformation("Retrieving matches with result: {Result}", result);
        return await _context.Matches
            .Where(m => m.Result == result)
            .OrderByDescending(m => m.StartTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<Match>> GetCompletedMatchesAsync()
    {
        _logger.LogInformation("Retrieving completed matches");
        return await _context.Matches
            .Where(m => m.EndTime != null)
            .OrderByDescending(m => m.StartTime)
            .ToListAsync();
    }

    public async Task<Match?> GetOngoingMatchAsync()
    {
        _logger.LogInformation("Checking for ongoing match");
        return await _context.Matches
            .Where(m => m.Result == "Ongoing")
            .OrderByDescending(m => m.StartTime)
            .FirstOrDefaultAsync();
    }
}
