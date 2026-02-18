using Web.Models;

namespace Web.Repositories;

/// <summary>
/// Repository interface for GameEvent data access
/// </summary>
public interface IGameEventRepository
{
    /// <summary>
    /// Create a new game event
    /// </summary>
    Task<GameEvent> CreateEventAsync(GameEvent gameEvent);
    
    /// <summary>
    /// Get all events for a specific match
    /// </summary>
    Task<IEnumerable<GameEvent>> GetEventsByMatchIdAsync(int matchId);
    
    /// <summary>
    /// Get events by type for a match
    /// </summary>
    Task<IEnumerable<GameEvent>> GetEventsByTypeAsync(int matchId, string eventType);
}
