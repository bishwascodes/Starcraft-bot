using Web.Models;

namespace Web.Repositories;

/// <summary>
/// Repository interface for Match data access
/// </summary>
public interface IMatchRepository
{
    /// <summary>
    /// Get all matches
    /// </summary>
    Task<IEnumerable<Match>> GetAllMatchesAsync();
    
    /// <summary>
    /// Get a specific match by ID
    /// </summary>
    Task<Match?> GetMatchByIdAsync(int id);
    
    /// <summary>
    /// Create a new match
    /// </summary>
    Task<Match> CreateMatchAsync(Match match);
    
    /// <summary>
    /// Update an existing match
    /// </summary>
    Task<Match?> UpdateMatchAsync(int id, Match match);
    
    /// <summary>
    /// Delete a match
    /// </summary>
    Task<bool> DeleteMatchAsync(int id);
    
    /// <summary>
    /// Get total count of matches
    /// </summary>
    Task<int> GetTotalMatchesAsync();
    
    /// <summary>
    /// Get matches by result (Win/Loss/Ongoing)
    /// </summary>
    Task<IEnumerable<Match>> GetMatchesByResultAsync(string result);
    
    /// <summary>
    /// Get completed matches only
    /// </summary>
    Task<IEnumerable<Match>> GetCompletedMatchesAsync();
    
    /// <summary>
    /// Check if there's an ongoing match
    /// </summary>
    Task<Match?> GetOngoingMatchAsync();
}
