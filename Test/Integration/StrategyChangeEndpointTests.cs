using System.Net;
using System.Net.Http.Json;

namespace Test.Integration;

/// <summary>
/// Integration tests for Bot Strategy Change Endpoint
/// Tests POST /api/bot/strategy endpoint functionality (1 point)
/// </summary>
public class StrategyChangeEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public StrategyChangeEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostStrategy_WithValidStrategy_ShouldReturnOk()
    {
        // Arrange
        var request = new { Strategy = "Aggressive" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task PostStrategy_WithValidStrategy_ShouldChangeStrategy()
    {
        // Arrange
        var request = new { Strategy = "Economic" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);
        var result = await response.Content.ReadFromJsonAsync<StrategyChangeResponse>();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Economic", result.NewStrategy);
        Assert.NotNull(result.Message);
        Assert.Contains("Economic", result.Message);
    }

    [Fact]
    public async Task PostStrategy_ShouldPersistStrategyChange()
    {
        // Arrange - Set strategy to Defensive
        var setRequest = new { Strategy = "Defensive" };
        await _client.PostAsJsonAsync("/api/bot/strategy", setRequest);

        // Act - Get current strategy
        var getResponse = await _client.GetAsync("/api/bot/strategy");
        var result = await getResponse.Content.ReadFromJsonAsync<StrategyGetResponse>();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Defensive", result.CurrentStrategy);
    }

    [Theory]
    [InlineData("Aggressive")]
    [InlineData("Economic")]
    [InlineData("Defensive")]
    [InlineData("Balanced")]
    public async Task PostStrategy_WithAllValidStrategies_ShouldSucceed(string strategy)
    {
        // Arrange
        var request = new { Strategy = strategy };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<StrategyChangeResponse>();
        Assert.NotNull(result);
        Assert.Equal(strategy, result.NewStrategy);
    }

    [Fact]
    public async Task PostStrategy_WithInvalidStrategy_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new { Strategy = "InvalidStrategy" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostStrategy_WithInvalidStrategy_ShouldReturnValidStrategies()
    {
        // Arrange
        var request = new { Strategy = "InvalidStrategy" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);
        var error = await response.Content.ReadFromJsonAsync<StrategyErrorResponse>();

        // Assert
        Assert.NotNull(error);
        Assert.NotNull(error.ValidStrategies);
        Assert.Contains("Aggressive", error.ValidStrategies);
        Assert.Contains("Economic", error.ValidStrategies);
        Assert.Contains("Defensive", error.ValidStrategies);
        Assert.Contains("Balanced", error.ValidStrategies);
    }

    [Fact]
    public async Task PostStrategy_WithEmptyStrategy_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new { Strategy = "" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.NotNull(error.Error);
        Assert.Contains("Strategy is required", error.Error);
    }

    [Fact]
    public async Task PostStrategy_CaseInsensitive_ShouldWork()
    {
        // Arrange - Test different casings
        var testCases = new[] { "aggressive", "AGGRESSIVE", "AgGrEsSiVe" };

        foreach (var casing in testCases)
        {
            // Act
            var request = new { Strategy = casing };
            var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            
            var result = await response.Content.ReadFromJsonAsync<StrategyChangeResponse>();
            Assert.NotNull(result);
            Assert.Equal("Aggressive", result.NewStrategy); // Should normalize to proper casing
        }
    }

    [Fact]
    public async Task PostStrategy_ShouldReturnPreviousStrategy()
    {
        // Arrange - Set initial strategy
        await _client.PostAsJsonAsync("/api/bot/strategy", new { Strategy = "Economic" });

        // Act - Change to different strategy
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", new { Strategy = "Aggressive" });
        var result = await response.Content.ReadFromJsonAsync<StrategyChangeResponse>();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Economic", result.PreviousStrategy);
        Assert.Equal("Aggressive", result.NewStrategy);
    }

    [Fact]
    public async Task PostStrategy_ShouldReturnTargets()
    {
        // Arrange
        var request = new { Strategy = "Economic" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);
        var result = await response.Content.ReadFromJsonAsync<StrategyChangeResponse>();

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Targets);
    }

    [Fact]
    public async Task GetStrategy_ShouldReturnCurrentStrategy()
    {
        // Arrange - Set a known strategy
        await _client.PostAsJsonAsync("/api/bot/strategy", new { Strategy = "Balanced" });

        // Act
        var response = await _client.GetAsync("/api/bot/strategy");
        var result = await response.Content.ReadFromJsonAsync<StrategyGetResponse>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
        Assert.Equal("Balanced", result.CurrentStrategy);
        Assert.NotNull(result.Description);
    }

    [Fact]
    public async Task PostStrategy_MultipleChanges_ShouldAllSucceed()
    {
        // Arrange - Array of strategy changes
        var strategies = new[] { "Aggressive", "Economic", "Defensive", "Balanced", "Aggressive" };

        // Act & Assert
        foreach (var strategy in strategies)
        {
            var request = new { Strategy = strategy };
            var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);
            
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            
            var result = await response.Content.ReadFromJsonAsync<StrategyChangeResponse>();
            Assert.NotNull(result);
            Assert.Equal(strategy, result.NewStrategy);
        }
    }

    [Fact]
    public async Task PostStrategy_ShouldReturnCorrectContentType()
    {
        // Arrange
        var request = new { Strategy = "Aggressive" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/strategy", request);

        // Assert
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }
}

// Response DTOs for deserialization
public record StrategyChangeResponse
{
    public string Message { get; init; } = string.Empty;
    public string PreviousStrategy { get; init; } = string.Empty;
    public string NewStrategy { get; init; } = string.Empty;
    public object? Targets { get; init; }
}

public record StrategyGetResponse
{
    public string CurrentStrategy { get; init; } = string.Empty;
    public object? Targets { get; init; }
    public string Description { get; init; } = string.Empty;
}

public record StrategyErrorResponse
{
    public string Error { get; init; } = string.Empty;
    public string[] ValidStrategies { get; init; } = Array.Empty<string>();
    public string Message { get; init; } = string.Empty;
}
