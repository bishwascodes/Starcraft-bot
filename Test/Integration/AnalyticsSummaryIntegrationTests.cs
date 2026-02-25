using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Web.Data;
using Web.Models;
using Xunit;

namespace Test;

/// <summary>
/// Integration tests for GET /api/analytics/summary.
/// Each test seeds specific match data directly into the in-memory SQLite database,
/// calls the endpoint, and verifies the aggregation math is correct.
/// </summary>
public class AnalyticsSummaryIntegrationTests
    : IClassFixture<TestWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public AnalyticsSummaryIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client  = factory.CreateClient();
    }

    // ── xUnit lifecycle ────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        // Wipe all matches before each test so tests are fully isolated
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StarcraftDbContext>();
        db.Matches.RemoveRange(db.Matches);
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // ── helpers ────────────────────────────────────────────────────────────

    private async Task SeedAsync(IEnumerable<Match> matches)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StarcraftDbContext>();
        db.Matches.AddRange(matches);
        await db.SaveChangesAsync();
    }

    private static Match CompletedMatch(
        string result,
        string strategy,
        int durationSeconds = 300,
        int finalWorkerCount  = 20,
        int finalMilitaryCount = 15)
    {
        var start = DateTime.UtcNow.AddDays(-1);
        return new Match
        {
            StartTime          = start,
            EndTime            = start.AddSeconds(durationSeconds),
            Result             = result,
            Strategy           = strategy,
            FinalWorkerCount   = finalWorkerCount,
            FinalMilitaryCount = finalMilitaryCount,
            Race               = "Terran"
        };
    }

    // ── GET /api/analytics/summary ─────────────────────────────────────────

    [Fact]
    public async Task GetSummary_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/analytics/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetSummary_WithNoMatches_ReturnsAllZeroes()
    {
        // DB is empty (cleared in InitializeAsync)
        var response = await _client.GetAsync("/api/analytics/summary");
        var summary  = await response.Content.ReadFromJsonAsync<AnalyticsSummaryDto>();

        Assert.NotNull(summary);
        Assert.Equal(0, summary.TotalMatches);
        Assert.Equal(0, summary.Wins);
        Assert.Equal(0, summary.Losses);
        Assert.Equal(0.0, summary.WinRate);
        Assert.Equal(0.0, summary.AvgWorkersAtPeak);
        Assert.Equal(0.0, summary.AvgMilitaryAtPeak);
        Assert.Equal(0.0, summary.AvgMatchDurationSeconds);
    }

    [Fact]
    public async Task GetSummary_WithThreeWinsAndTwoLosses_WinRateIsPointSix()
    {
        await SeedAsync(new[]
        {
            CompletedMatch("Win",  "Aggressive"),
            CompletedMatch("Win",  "Aggressive"),
            CompletedMatch("Win",  "Balanced"),
            CompletedMatch("Loss", "Defensive"),
            CompletedMatch("Loss", "Aggressive"),
        });

        var summary = await _client
            .GetFromJsonAsync<AnalyticsSummaryDto>("/api/analytics/summary");

        Assert.NotNull(summary);
        Assert.Equal(5, summary!.TotalMatches);
        Assert.Equal(3, summary.Wins);
        Assert.Equal(2, summary.Losses);
        Assert.Equal(0.6, summary.WinRate, precision: 10);  // 3 / 5 = 0.6
    }

    [Fact]
    public async Task GetSummary_WithSeededMatches_AveragesAreCorrect()
    {
        // Match A: workers=20, military=10, duration=300 s
        // Match B: workers=40, military=30, duration=500 s
        // Expected averages: workers=30, military=20, duration=400
        await SeedAsync(new[]
        {
            CompletedMatch("Win",  "Balanced", durationSeconds:300, finalWorkerCount:20, finalMilitaryCount:10),
            CompletedMatch("Loss", "Balanced", durationSeconds:500, finalWorkerCount:40, finalMilitaryCount:30),
        });

        var summary = await _client
            .GetFromJsonAsync<AnalyticsSummaryDto>("/api/analytics/summary");

        Assert.NotNull(summary);
        Assert.Equal(2,     summary!.TotalMatches);
        Assert.Equal(30.0,  summary.AvgWorkersAtPeak,          precision: 5);  // (20+40)/2
        Assert.Equal(20.0,  summary.AvgMilitaryAtPeak,         precision: 5);  // (10+30)/2
        Assert.Equal(400.0, summary.AvgMatchDurationSeconds,   precision: 5);  // (300+500)/2
    }

    [Fact]
    public async Task GetSummary_MostUsedStrategy_IdentifiedCorrectly()
    {
        // Aggressive used 3 times, Balanced and Defensive once each
        await SeedAsync(new[]
        {
            CompletedMatch("Win",  "Aggressive"),
            CompletedMatch("Win",  "Aggressive"),
            CompletedMatch("Loss", "Aggressive"),
            CompletedMatch("Win",  "Balanced"),
            CompletedMatch("Loss", "Defensive"),
        });

        var summary = await _client
            .GetFromJsonAsync<AnalyticsSummaryDto>("/api/analytics/summary");

        Assert.NotNull(summary);
        Assert.Equal("Aggressive", summary!.MostUsedStrategy);
    }

    [Fact]
    public async Task GetSummary_OngoingMatch_IsExcludedFromAggregation()
    {
        // One completed win + one ongoing match (EndTime = null)
        var start = DateTime.UtcNow.AddDays(-1);
        await SeedAsync(new[]
        {
            CompletedMatch("Win", "Balanced"),
            new Match   // ongoing – no EndTime
            {
                StartTime  = start,
                EndTime    = null,
                Result     = "Ongoing",
                Strategy   = "Aggressive",
                Race       = "Terran"
            }
        });

        var summary = await _client
            .GetFromJsonAsync<AnalyticsSummaryDto>("/api/analytics/summary");

        Assert.NotNull(summary);
        // The ongoing match must not inflate the count
        Assert.Equal(1, summary!.TotalMatches);
        Assert.Equal(1, summary.Wins);
        Assert.Equal(0, summary.Losses);
    }

    [Fact]
    public async Task GetSummary_AllWins_WinRateIsOne()
    {
        await SeedAsync(new[]
        {
            CompletedMatch("Win", "Balanced"),
            CompletedMatch("Win", "Balanced"),
            CompletedMatch("Win", "Balanced"),
        });

        var summary = await _client
            .GetFromJsonAsync<AnalyticsSummaryDto>("/api/analytics/summary");

        Assert.NotNull(summary);
        Assert.Equal(3,   summary!.TotalMatches);
        Assert.Equal(3,   summary.Wins);
        Assert.Equal(0,   summary.Losses);
        Assert.Equal(1.0, summary.WinRate, precision: 10);
    }

    [Fact]
    public async Task GetSummary_AllLosses_WinRateIsZero()
    {
        await SeedAsync(new[]
        {
            CompletedMatch("Loss", "Defensive"),
            CompletedMatch("Loss", "Defensive"),
        });

        var summary = await _client
            .GetFromJsonAsync<AnalyticsSummaryDto>("/api/analytics/summary");

        Assert.NotNull(summary);
        Assert.Equal(2,   summary!.TotalMatches);
        Assert.Equal(0,   summary.Wins);
        Assert.Equal(2,   summary.Losses);
        Assert.Equal(0.0, summary.WinRate, precision: 10);
    }
}

// ── DTO for deserialising /api/analytics/summary ───────────────────────────

public class AnalyticsSummaryDto
{
    public int    TotalMatches           { get; set; }
    public int    Wins                   { get; set; }
    public int    Losses                 { get; set; }
    public double WinRate                { get; set; }
    public double AvgWorkersAtPeak       { get; set; }
    public double AvgMilitaryAtPeak      { get; set; }
    public double AvgMatchDurationSeconds { get; set; }
    public string MostUsedStrategy       { get; set; } = string.Empty;
}
