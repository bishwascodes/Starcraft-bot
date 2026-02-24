using Microsoft.EntityFrameworkCore;
using Web.Data;
using Web.Models;

namespace Web.Repositories;

/// <summary>
/// Repository implementation for GameEvent data access
/// </summary>
public class GameEventRepository : IGameEventRepository
{
    private readonly StarcraftDbContext _context;
    private readonly ILogger<GameEventRepository> _logger;

    public GameEventRepository(StarcraftDbContext context, ILogger<GameEventRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<GameEvent> CreateEventAsync(GameEvent gameEvent)
    {
        _logger.LogInformation("Creating game event: {EventType} for match {MatchId}", 
            gameEvent.EventType, gameEvent.MatchId);
        
        gameEvent.Timestamp = DateTime.UtcNow;
        _context.GameEvents.Add(gameEvent);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Game event created with ID: {EventId}", gameEvent.Id);
        return gameEvent;
    }

    public async Task<IEnumerable<GameEvent>> GetEventsByMatchIdAsync(int matchId)
    {
        _logger.LogInformation("Retrieving events for match {MatchId}", matchId);
        return await _context.GameEvents
            .Where(e => e.MatchId == matchId)
            .OrderBy(e => e.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<GameEvent>> GetEventsByTypeAsync(int matchId, string eventType)
    {
        _logger.LogInformation("Retrieving {EventType} events for match {MatchId}", eventType, matchId);
        return await _context.GameEvents
            .Where(e => e.MatchId == matchId && e.EventType == eventType)
            .OrderBy(e => e.Timestamp)
            .ToListAsync();
    }
}
