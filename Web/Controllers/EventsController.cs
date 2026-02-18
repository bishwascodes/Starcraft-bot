using Microsoft.AspNetCore.Mvc;
using Web.DTOs;
using Web.Models;
using Web.Repositories;

namespace Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Game Events")]
public class EventsController : ControllerBase
{
    private readonly IGameEventRepository _eventRepository;
    private readonly ILogger<EventsController> _logger;

    public EventsController(IGameEventRepository eventRepository, ILogger<EventsController> logger)
    {
        _eventRepository = eventRepository;
        _logger = logger;
    }

    /// <summary>
    /// Create a new game event
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(GameEventDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GameEventDto>> CreateEvent([FromBody] CreateGameEventDto dto)
    {
        _logger.LogInformation("Creating event: {EventType} for match {MatchId}", dto.EventType, dto.MatchId);

        var gameEvent = new GameEvent
        {
            MatchId = dto.MatchId,
            EventType = dto.EventType,
            Description = dto.Description,
            Timestamp = dto.Timestamp
        };

        var created = await _eventRepository.CreateEventAsync(gameEvent);

        var result = new GameEventDto
        {
            Id = created.Id,
            MatchId = created.MatchId,
            Timestamp = created.Timestamp,
            EventType = created.EventType,
            Description = created.Description
        };

        return CreatedAtAction(nameof(GetEventsByMatch), new { matchId = created.MatchId }, result);
    }

    /// <summary>
    /// Get timeline of events for a specific match
    /// </summary>
    [HttpGet("matches/{matchId}")]
    [ProducesResponseType(typeof(IEnumerable<GameEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<GameEventDto>>> GetEventsByMatch(int matchId)
    {
        _logger.LogInformation("Getting events for match {MatchId}", matchId);

        var events = await _eventRepository.GetEventsByMatchIdAsync(matchId);

        var result = events.Select(e => new GameEventDto
        {
            Id = e.Id,
            MatchId = e.MatchId,
            Timestamp = e.Timestamp,
            EventType = e.EventType,
            Description = e.Description
        });

        return Ok(result);
    }

    /// <summary>
    /// Get events of a specific type for a match
    /// </summary>
    [HttpGet("matches/{matchId}/type/{eventType}")]
    [ProducesResponseType(typeof(IEnumerable<GameEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<GameEventDto>>> GetEventsByType(int matchId, string eventType)
    {
        _logger.LogInformation("Getting {EventType} events for match {MatchId}", eventType, matchId);

        var events = await _eventRepository.GetEventsByTypeAsync(matchId, eventType);

        var result = events.Select(e => new GameEventDto
        {
            Id = e.Id,
            MatchId = e.MatchId,
            Timestamp = e.Timestamp,
            EventType = e.EventType,
            Description = e.Description
        });

        return Ok(result);
    }
}

/// <summary>
/// DTO for creating game events
/// </summary>
public class CreateGameEventDto
{
    public int MatchId { get; set; }
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
