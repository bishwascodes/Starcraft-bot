using Microsoft.AspNetCore.Mvc;
using Web.DTOs;
using Web.Models;
using Web.Repositories;

namespace Web.Controllers;

/// <summary>
/// API endpoints for managing match history and statistics
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Tags("Match History")]
[Produces("application/json")]
public class MatchesController : ControllerBase
{
    private readonly IMatchRepository _matchRepository;
    private readonly IGameEventRepository _eventRepository;
    private readonly ILogger<MatchesController> _logger;

    public MatchesController(
        IMatchRepository matchRepository, 
        IGameEventRepository eventRepository,
        ILogger<MatchesController> logger)
    {
        _matchRepository = matchRepository;
        _eventRepository = eventRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all historical matches with optional filtering
    /// </summary>
    /// <param name="strategy">Filter by strategy (aggressive/economic/defensive/balanced)</param>
    /// <param name="result">Filter by result (win/loss/ongoing)</param>
    /// <param name="from">Start date (ISO 8601)</param>
    /// <param name="to">End date (ISO 8601)</param>
    /// <param name="limit">Max results returned (default 20)</param>
    /// <returns>List of matches</returns>
    /// <response code="200">Returns the list of matches</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MatchDto>>> GetAllMatches(
        [FromQuery] string? strategy = null,
        [FromQuery] string? result = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int limit = 20)
    {
        _logger.LogInformation("API: Getting all matches with filters");
        var matches = await _matchRepository.GetAllMatchesAsync();
        var filtered = matches.AsQueryable();
        if (!string.IsNullOrEmpty(strategy))
            filtered = filtered.Where(m => m.Strategy != null && m.Strategy.ToLower() == strategy.ToLower());
        if (!string.IsNullOrEmpty(result))
            filtered = filtered.Where(m => m.Result.ToLower() == result.ToLower());
        if (from.HasValue)
            filtered = filtered.Where(m => m.StartTime >= from.Value);
        if (to.HasValue)
            filtered = filtered.Where(m => m.StartTime <= to.Value);
        var matchDtos = filtered
            .OrderByDescending(m => m.StartTime)
            .Take(limit > 0 ? limit : 20)
            .Select(MapToDto)
            .ToList();
        return Ok(matchDtos);
    }

    /// <summary>
    /// Get a specific match by ID
    /// </summary>
    /// <param name="id">The match ID</param>
    /// <returns>Match details</returns>
    /// <response code="200">Returns the match</response>
    /// <response code="404">If the match is not found</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MatchDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MatchDto>> GetMatch(int id)
    {
        _logger.LogInformation("API: Getting match {MatchId}", id);
        
        var match = await _matchRepository.GetMatchByIdAsync(id);
        
        if (match == null)
        {
            _logger.LogWarning("Match {MatchId} not found", id);
            return NotFound(new { error = $"Match with ID {id} not found" });
        }

        return Ok(MapToDto(match));
    }

    /// <summary>
    /// Get aggregate statistics across all matches
    /// </summary>
    /// <returns>Statistical summary of all matches</returns>
    /// <response code="200">Returns the statistics</response>
    [HttpGet("statistics")]
    [ProducesResponseType(typeof(MatchStatisticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MatchStatisticsDto>> GetStatistics()
    {
        _logger.LogInformation("API: Getting match statistics");
        
        var allMatches = await _matchRepository.GetAllMatchesAsync();
        var matchList = allMatches.ToList();
        var completedMatches = matchList.Where(m => m.EndTime != null).ToList();

        var statistics = new MatchStatisticsDto
        {
            TotalMatches = matchList.Count,
            TotalWins = matchList.Count(m => m.Result == "Win"),
            TotalLosses = matchList.Count(m => m.Result == "Loss"),
            OngoingMatches = matchList.Count(m => m.Result == "Ongoing"),
            WinRate = matchList.Any() 
                ? (double)matchList.Count(m => m.Result == "Win") / matchList.Count(m => m.Result != "Ongoing") * 100 
                : 0,
            AverageDurationSeconds = completedMatches.Any() 
                ? completedMatches.Average(m => m.DurationSeconds ?? 0) 
                : 0,
            ExpansionRate = matchList.Any() 
                ? (double)matchList.Count(m => m.DidExpand) / matchList.Count * 100 
                : 0,
            AverageUpgrades = matchList.Any() 
                ? matchList.Average(m => m.UpgradesCompleted) 
                : 0,
            AverageFinalWorkers = completedMatches.Any() 
                ? completedMatches.Average(m => m.FinalWorkerCount) 
                : 0,
            AverageFinalMilitary = completedMatches.Any() 
                ? completedMatches.Average(m => m.FinalMilitaryCount) 
                : 0,
            TotalMilitaryCreated = matchList.Sum(m => m.TotalMilitaryCreated),
            MostRecentMatch = matchList.Any() 
                ? MapToDto(matchList.OrderByDescending(m => m.StartTime).First()) 
                : null,
            LongestMatch = completedMatches.Any() 
                ? MapToDto(completedMatches.OrderByDescending(m => m.DurationSeconds).First()) 
                : null
        };

        _logger.LogInformation("Statistics: {TotalMatches} matches, {WinRate:F1}% win rate", 
            statistics.TotalMatches, statistics.WinRate);

        return Ok(statistics);
    }

    /// <summary>
    /// Start a new match (creates a match record)
    /// </summary>
    /// <param name="createDto">Optional race information</param>
    /// <returns>The newly created match</returns>
    /// <response code="201">Returns the newly created match</response>
    /// <response code="400">If there's already an ongoing match</response>
    [HttpPost]
    [ProducesResponseType(typeof(MatchDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MatchDto>> CreateMatch([FromBody] CreateMatchDto? createDto = null)
    {
        _logger.LogInformation("API: Creating new match");

        // Check if there's already an ongoing match
        var ongoingMatch = await _matchRepository.GetOngoingMatchAsync();
        if (ongoingMatch != null)
        {
            _logger.LogWarning("Cannot create match: Match {MatchId} is still ongoing", ongoingMatch.Id);
            return BadRequest(new 
            { 
                error = "There is already an ongoing match", 
                ongoingMatchId = ongoingMatch.Id,
                message = $"Please finish or update match {ongoingMatch.Id} before starting a new one"
            });
        }

        var match = new Match
        {
            StartTime = DateTime.UtcNow,
            Result = "Ongoing",
            Race = createDto?.Race,
            Strategy = string.IsNullOrWhiteSpace(createDto?.Strategy) ? "Defensive" : createDto?.Strategy
        };

        var createdMatch = await _matchRepository.CreateMatchAsync(match);
        var matchDto = MapToDto(createdMatch);

        _logger.LogInformation("Match {MatchId} created successfully", createdMatch.Id);

        return CreatedAtAction(
            nameof(GetMatch), 
            new { id = createdMatch.Id }, 
            matchDto);
    }

    /// <summary>
    /// Update a match when it ends
    /// </summary>
    /// <param name="id">The match ID to update</param>
    /// <param name="updateDto">The final match statistics</param>
    /// <returns>The updated match</returns>
    /// <response code="200">Returns the updated match</response>
    /// <response code="404">If the match is not found</response>
    /// <response code="400">If the result is invalid</response>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(MatchDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MatchDto>> UpdateMatch(int id, [FromBody] UpdateMatchDto updateDto)
    {
        _logger.LogInformation("API: Updating match {MatchId} with result: {Result}", id, updateDto.Result);

        // Validate result
        if (updateDto.Result != "Win" && updateDto.Result != "Loss" && updateDto.Result != "Ongoing")
        {
            return BadRequest(new 
            { 
                error = "Invalid result value", 
                message = "Result must be 'Win', 'Loss', or 'Ongoing'" 
            });
        }

        var matchToUpdate = new Match
        {
            FinalWorkerCount = updateDto.FinalWorkerCount,
            FinalMilitaryCount = updateDto.FinalMilitaryCount,
            FinalMinerals = updateDto.FinalMinerals,
            FinalGas = updateDto.FinalGas,
            DidExpand = updateDto.DidExpand,
            UpgradesCompleted = updateDto.UpgradesCompleted,
            Result = updateDto.Result,
            TotalMilitaryCreated = updateDto.TotalMilitaryCreated,
            Strategy = updateDto.Strategy
        };

        var updatedMatch = await _matchRepository.UpdateMatchAsync(id, matchToUpdate);
        
        if (updatedMatch == null)
        {
            _logger.LogWarning("Match {MatchId} not found for update", id);
            return NotFound(new { error = $"Match with ID {id} not found" });
        }

        _logger.LogInformation("Match {MatchId} updated successfully with result: {Result}", 
            id, updatedMatch.Result);

        return Ok(MapToDto(updatedMatch));
    }

    /// <summary>
    /// Delete a match
    /// </summary>
    /// <param name="id">The match ID to delete</param>
    /// <returns>No content</returns>
    /// <response code="204">Match deleted successfully</response>
    /// <response code="404">If the match is not found</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMatch(int id)
    {
        _logger.LogInformation("API: Deleting match {MatchId}", id);

        var result = await _matchRepository.DeleteMatchAsync(id);
        
        if (!result)
        {
            _logger.LogWarning("Match {MatchId} not found for deletion", id);
            return NotFound(new { error = $"Match with ID {id} not found" });
        }

        _logger.LogInformation("Match {MatchId} deleted successfully", id);
        return NoContent();
    }

    /// <summary>
    /// Get matches filtered by result (Win/Loss/Ongoing)
    /// </summary>
    /// <param name="result">Filter by result: Win, Loss, or Ongoing</param>
    /// <returns>List of matches with the specified result</returns>
    /// <response code="200">Returns the filtered matches</response>
    [HttpGet("by-result/{result}")]
    [ProducesResponseType(typeof(IEnumerable<MatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MatchDto>>> GetMatchesByResult(string result)
    {
        _logger.LogInformation("API: Getting matches with result: {Result}", result);
        
        var matches = await _matchRepository.GetMatchesByResultAsync(result);
        var matchDtos = matches.Select(MapToDto);
        
        return Ok(matchDtos);
    }

    /// <summary>
    /// Get the current ongoing match if any
    /// </summary>
    /// <returns>The ongoing match or 404 if none exists</returns>
    /// <response code="200">Returns the ongoing match</response>
    /// <response code="404">If no ongoing match exists</response>
    [HttpGet("ongoing")]
    [ProducesResponseType(typeof(MatchDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MatchDto>> GetOngoingMatch()
    {
        _logger.LogInformation("API: Getting ongoing match");
        
        var match = await _matchRepository.GetOngoingMatchAsync();
        
        if (match == null)
        {
            return NotFound(new { message = "No ongoing match" });
        }

        return Ok(MapToDto(match));
    }

    /// <summary>
    /// Get timeline of events for a specific match
    /// </summary>
    /// <param name="id">The match ID</param>
    /// <returns>List of game events for the match</returns>
    /// <response code="200">Returns the list of events</response>
    [HttpGet("{id}/events")]
    [ProducesResponseType(typeof(IEnumerable<GameEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<GameEventDto>>> GetMatchEvents(int id)
    {
        _logger.LogInformation("API: Getting events for match {MatchId}", id);

        var events = await _eventRepository.GetEventsByMatchIdAsync(id);

        var eventDtos = events.Select(e => new GameEventDto
        {
            Id = e.Id,
            MatchId = e.MatchId,
            Timestamp = e.Timestamp,
            EventType = e.EventType,
            Description = e.Description
        });

        return Ok(eventDtos);
    }

    private static MatchDto MapToDto(Match match)
    {
        return new MatchDto
        {
            Id = match.Id,
            StartTime = match.StartTime,
            EndTime = match.EndTime,
            FinalWorkerCount = match.FinalWorkerCount,
            FinalMilitaryCount = match.FinalMilitaryCount,
            FinalMinerals = match.FinalMinerals,
            FinalGas = match.FinalGas,
            DidExpand = match.DidExpand,
            UpgradesCompleted = match.UpgradesCompleted,
            Result = match.Result,
            TotalMilitaryCreated = match.TotalMilitaryCreated,
            Race = match.Race,
            DurationSeconds = match.DurationSeconds
        };
    }
}
