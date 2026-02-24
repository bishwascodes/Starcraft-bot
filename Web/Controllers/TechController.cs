using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Data;
using Web.Models;

namespace Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Tech Progression")]
public class TechController : ControllerBase
{
    private readonly StarcraftDbContext _context;
    private readonly ILogger<TechController> _logger;

    public TechController(StarcraftDbContext context, ILogger<TechController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get all tech upgrades for a specific match
    /// </summary>
    /// <param name="matchId">The match ID</param>
    /// <returns>List of tech upgrades with completion times</returns>
    /// <response code="200">Returns the list of tech upgrades</response>
    /// <response code="404">If the match is not found</response>
    [HttpGet("matches/{matchId}")]
    [ProducesResponseType(typeof(List<TechUpgradeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<TechUpgradeDto>>> GetMatchTech(int matchId)
    {
        _logger.LogInformation("Getting tech upgrades for match {MatchId}", matchId);

        var match = await _context.Matches.FindAsync(matchId);
        
        if (match == null)
        {
            _logger.LogWarning("Match {MatchId} not found", matchId);
            return NotFound(new { error = $"Match with ID {matchId} not found" });
        }

        var techUpgrades = await _context.TechUpgrades
            .Where(t => t.MatchId == matchId)
            .OrderBy(t => t.CompletionTime)
            .Select(t => new TechUpgradeDto
            {
                Id = t.Id,
                UpgradeName = t.UpgradeName,
                CompletionTime = t.CompletionTime,
                TimeSinceMatchStart = (int)(t.CompletionTime - match.StartTime).TotalSeconds
            })
            .ToListAsync();

        _logger.LogInformation("Found {Count} tech upgrades for match {MatchId}", techUpgrades.Count, matchId);

        return Ok(techUpgrades);
    }

    /// <summary>
    /// Log a tech upgrade completion
    /// </summary>
    /// <param name="dto">Tech upgrade data</param>
    /// <returns>Created tech upgrade record</returns>
    /// <response code="201">Tech upgrade logged successfully</response>
    /// <response code="400">If the request is invalid</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> LogTechUpgrade([FromBody] CreateTechUpgradeDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UpgradeName))
        {
            return BadRequest(new { error = "UpgradeName is required" });
        }

        var match = await _context.Matches.FindAsync(dto.MatchId);
        if (match == null)
        {
            return BadRequest(new { error = $"Match with ID {dto.MatchId} not found" });
        }

        var techUpgrade = new TechUpgrade
        {
            MatchId = dto.MatchId,
            UpgradeName = dto.UpgradeName,
            CompletionTime = dto.CompletionTime
        };

        _context.TechUpgrades.Add(techUpgrade);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Tech upgrade logged: {UpgradeName} for Match {MatchId}", 
            dto.UpgradeName, dto.MatchId);

        return CreatedAtAction(nameof(GetMatchTech), 
            new { matchId = dto.MatchId }, 
            new TechUpgradeDto
            {
                Id = techUpgrade.Id,
                UpgradeName = techUpgrade.UpgradeName,
                CompletionTime = techUpgrade.CompletionTime,
                TimeSinceMatchStart = (int)(techUpgrade.CompletionTime - match.StartTime).TotalSeconds
            });
    }

    /// <summary>
    /// Get statistics about tech progression across all matches
    /// </summary>
    /// <returns>Tech progression statistics</returns>
    /// <response code="200">Returns tech statistics</response>
    [HttpGet("statistics")]
    [ProducesResponseType(typeof(TechStatisticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TechStatisticsDto>> GetTechStatistics()
    {
        _logger.LogInformation("Getting tech progression statistics");

        var allUpgrades = await _context.TechUpgrades.ToListAsync();
        var matches = await _context.Matches.Where(m => m.EndTime != null).ToListAsync();

        var stats = new TechStatisticsDto
        {
            TotalUpgrades = allUpgrades.Count,
            UniqueUpgrades = allUpgrades.Select(u => u.UpgradeName).Distinct().Count(),
            AverageUpgradesPerMatch = matches.Any() ? (double)allUpgrades.Count / matches.Count : 0,
            MostCommonUpgrade = allUpgrades.Any() 
                ? allUpgrades.GroupBy(u => u.UpgradeName)
                            .OrderByDescending(g => g.Count())
                            .First()
                            .Key
                : null,
            MatchesWithUpgrades = await _context.Matches
                .Where(m => m.UpgradesCompleted > 0)
                .CountAsync()
        };

        return Ok(stats);
    }
}

public record CreateTechUpgradeDto
{
    public int MatchId { get; init; }
    public string UpgradeName { get; init; } = string.Empty;
    public DateTime CompletionTime { get; init; }
}

public record TechUpgradeDto
{
    public int Id { get; init; }
    public string UpgradeName { get; init; } = string.Empty;
    public DateTime CompletionTime { get; init; }
    public int TimeSinceMatchStart { get; init; }
}

public record TechStatisticsDto
{
    public int TotalUpgrades { get; init; }
    public int UniqueUpgrades { get; init; }
    public double AverageUpgradesPerMatch { get; init; }
    public string? MostCommonUpgrade { get; init; }
    public int MatchesWithUpgrades { get; init; }
}
