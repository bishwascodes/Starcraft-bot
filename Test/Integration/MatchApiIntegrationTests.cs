using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Test;

/// <summary>
/// Integration tests for Match API endpoints (1 point)
/// Tests actual HTTP calls to /api/matches endpoints
/// </summary>
public class MatchApiIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public MatchApiIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllMatches_ShouldReturnOkResult()
    {
        // Act
        var response = await _client.GetAsync("/api/matches");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var matches = await response.Content.ReadFromJsonAsync<List<MatchDto>>();
        Assert.NotNull(matches);
    }

    [Fact]
    public async Task GetStatistics_ShouldReturnValidStatistics()
    {
        // Act
        var response = await _client.GetAsync("/api/matches/statistics");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stats = await response.Content.ReadFromJsonAsync<StatisticsDto>();
        Assert.NotNull(stats);
        Assert.True(stats!.TotalMatches >= 0);
        Assert.InRange(stats.WinRate, 0, 100);
    }

    [Fact]
    public async Task GetMatchById_WithValidId_ShouldReturnMatch()
    {
        // Arrange - First get all matches to get a valid ID
        var allMatchesResponse = await _client.GetAsync("/api/matches");
        var matches = await allMatchesResponse.Content.ReadFromJsonAsync<List<MatchDto>>();
        
        if (matches?.Count > 0)
        {
            var firstMatchId = matches[0].Id;

            // Act
            var response = await _client.GetAsync($"/api/matches/{firstMatchId}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var match = await response.Content.ReadFromJsonAsync<MatchDto>();
            Assert.NotNull(match);
            Assert.Equal(firstMatchId, match!.Id);
        }
    }

    [Fact]
    public async Task GetMatchById_WithInvalidId_ShouldReturnNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/matches/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ApiEndpoints_ShouldReturnJsonContentType()
    {
        // Act
        var response = await _client.GetAsync("/api/matches");

        // Assert
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetMatches_ResponseShouldContainRequiredFields()
    {
        // Act
        var response = await _client.GetAsync("/api/matches");
        var matches = await response.Content.ReadFromJsonAsync<List<MatchDto>>();

        // Assert
        if (matches?.Count > 0)
        {
            var firstMatch = matches[0];
            Assert.True(firstMatch.Id > 0);
            Assert.NotNull(firstMatch.Race);
            Assert.NotNull(firstMatch.Result);
            Assert.True(firstMatch.StartTime < DateTime.UtcNow.AddDays(1));
        }
    }

    [Fact]
    public async Task GetStatistics_ShouldCalculateCorrectly()
    {
        // Arrange
        var matchesResponse = await _client.GetAsync("/api/matches");
        var matches = await matchesResponse.Content.ReadFromJsonAsync<List<MatchDto>>();

        // Act
        var statsResponse = await _client.GetAsync("/api/matches/statistics");
        var stats = await statsResponse.Content.ReadFromJsonAsync<StatisticsDto>();

        // Assert
        if (matches?.Count > 0)
        {
            Assert.Equal(matches.Count, stats!.TotalMatches);
            
            var completedMatches = matches.Where(m => m.Result != "Ongoing").ToList();
            if (completedMatches.Any())
            {
                var wins = completedMatches.Count(m => m.Result == "Win");
                var expectedWinRate = (double)wins / completedMatches.Count * 100;
                Assert.Equal(expectedWinRate, stats.WinRate, 1); // Within 1% tolerance
            }
        }
    }

    [Fact]
    public async Task MultipleRequests_ShouldNotCauseRaceConditions()
    {
        // Act - Send multiple concurrent requests
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => _client.GetAsync("/api/matches"))
            .ToArray();

        var responses = await Task.WhenAll(tasks);

        // Assert - All should succeed
        Assert.All(responses, r => Assert.True(r.IsSuccessStatusCode));
    }
}

// DTOs for testing
public class MatchDto
{
    public int Id { get; set; }
    public string Race { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int FinalWorkerCount { get; set; }
    public int FinalMilitaryCount { get; set; }
    public int? DurationSeconds { get; set; }
}

public class StatisticsDto
{
    public int TotalMatches { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public double WinRate { get; set; }
    public double AverageDurationSeconds { get; set; }
}
