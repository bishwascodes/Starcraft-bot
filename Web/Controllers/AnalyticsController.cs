using Microsoft.AspNetCore.Mvc;
using Web.Models;
using Web.Repositories;
using Web.DTOs;

namespace Web.Controllers;

[ApiController]
[Route("api/analytics")]
[Tags("Analytics")]
[Produces("application/json")]
public class AnalyticsController : ControllerBase
{
    private readonly IMatchRepository _matchRepository;
    private readonly IGameEventRepository _eventRepository;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(
        IMatchRepository matchRepository,
        IGameEventRepository eventRepository,
        ILogger<AnalyticsController> logger)
    {
        _matchRepository = matchRepository;
        _eventRepository = eventRepository;
        _logger = logger;
    }

    // GET /api/analytics/summary
    [HttpGet("summary")]
    public async Task<ActionResult<object>> GetSummary()
    {
        var matches = (await _matchRepository.GetAllMatchesAsync()).Where(m => m.EndTime != null).ToList();
        int totalMatches = matches.Count;
        int wins = matches.Count(m => m.Result == "Win");
        int losses = matches.Count(m => m.Result == "Loss");
        double winRate = totalMatches > 0 ? (double)wins / totalMatches : 0;
        double avgWorkersAtPeak = matches.Any() ? matches.Average(m => m.FinalWorkerCount) : 0;
        double avgMilitaryAtPeak = matches.Any() ? matches.Average(m => m.FinalMilitaryCount) : 0;
        double avgMatchDurationSeconds = matches.Any() ? matches.Average(m => m.DurationSeconds ?? 0) : 0;
        string mostUsedStrategy = matches.GroupBy(m => m.Strategy ?? "Unknown")
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault() ?? "Unknown";
        return Ok(new
        {
            totalMatches,
            wins,
            losses,
            winRate,
            avgWorkersAtPeak,
            avgMilitaryAtPeak,
            avgMatchDurationSeconds,
            mostUsedStrategy
        });
    }

    // GET /api/analytics/by-strategy
    [HttpGet("by-strategy")]
    public async Task<ActionResult<object>> GetByStrategy()
    {
        var matches = (await _matchRepository.GetAllMatchesAsync()).Where(m => m.EndTime != null).ToList();
        var grouped = matches.GroupBy(m => m.Strategy ?? "Unknown")
            .Select(g => new
            {
                strategy = g.Key,
                totalMatches = g.Count(),
                wins = g.Count(m => m.Result == "Win"),
                losses = g.Count(m => m.Result == "Loss"),
                winRate = g.Any() ? (double)g.Count(m => m.Result == "Win") / g.Count() : 0,
                avgWorkersAtPeak = g.Any() ? g.Average(m => m.FinalWorkerCount) : 0,
                avgMilitaryAtPeak = g.Any() ? g.Average(m => m.FinalMilitaryCount) : 0,
                avgMatchDurationSeconds = g.Any() ? g.Average(m => m.DurationSeconds ?? 0) : 0
            })
            .OrderByDescending(x => x.totalMatches)
            .ToList();
        return Ok(grouped);
    }

    // GET /api/analytics/events/frequency
    [HttpGet("events/frequency")]
    public async Task<ActionResult<object>> GetEventFrequencies()
    {
        var events = new List<GameEvent>();
        var matches = await _matchRepository.GetAllMatchesAsync();
        foreach (var match in matches)
        {
            var matchEvents = await _eventRepository.GetEventsByMatchIdAsync(match.Id);
            events.AddRange(matchEvents);
        }
        var freq = events.GroupBy(e => e.EventType)
            .Select(g => new { eventType = g.Key, count = g.Count() })
            .OrderByDescending(x => x.count)
            .ToList();
        return Ok(freq);
    }
}
