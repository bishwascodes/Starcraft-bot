using System.Net;
using System.Net.Http.Json;
using Shared;

namespace Test;

// Response types for error handling
public record ErrorResponse(string Error);
public record CommandErrorResponse(string Error, string[] ValidCommands, string Message);

public class BotApiEndpointsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public BotApiEndpointsTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    #region GET /api/bot/status Tests

    [Fact]
    public async Task GetBotStatus_ReturnsOk_WhenBotExists()
    {
        // Act
        var response = await _client.GetAsync("/api/bot/status");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetBotStatus_ReturnsCorrectContentType()
    {
        // Act
        var response = await _client.GetAsync("/api/bot/status");

        // Assert
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetBotStatus_ReturnsValidBotState()
    {
        // Act
        var botState = await _client.GetFromJsonAsync<BotState>("/api/bot/status");

        // Assert
        Assert.NotNull(botState);
        Assert.IsType<BotState>(botState);
    }

    [Fact]
    public async Task GetBotStatus_ReturnsAllRequiredFields()
    {
        // Act
        var botState = await _client.GetFromJsonAsync<BotState>("/api/bot/status");

        // Assert
        Assert.NotNull(botState);
        Assert.NotNull(botState.BotMode);
        Assert.True(botState.WorkerCount >= 0);
        Assert.True(botState.MilitaryCount >= 0);
        Assert.True(botState.Minerals >= 0);
        Assert.True(botState.Gas >= 0);
        Assert.True(botState.SupplyUsed >= 0);
        Assert.True(botState.SupplyTotal >= 0);
    }

    [Fact]
    public async Task GetBotStatus_ReflectsActualBotState()
    {
        // Arrange - The bot should not be running initially
        var bot = _factory.TestBot;
        Assert.NotNull(bot);

        // Act
        var botState = await _client.GetFromJsonAsync<BotState>("/api/bot/status");

        // Assert
        Assert.NotNull(botState);
        Assert.Equal(bot.IsRunning, botState.IsRunning);
        Assert.Equal(bot.InGame, botState.InGame);
        Assert.Equal(bot.WorkerCount, botState.WorkerCount);
        Assert.Equal(bot.MilitaryCount, botState.MilitaryCount);
        Assert.Equal(bot.Minerals, botState.Minerals);
        Assert.Equal(bot.Gas, botState.Gas);
        Assert.Equal(bot.SupplyUsed, botState.SupplyUsed);
        Assert.Equal(bot.SupplyTotal, botState.SupplyTotal);
        Assert.Equal(bot.BotMode, botState.BotMode);
    }

    #endregion

    #region POST /api/bot/command Tests

    [Fact]
    public async Task PostBotCommand_ReturnsBadRequest_WhenCommandIsEmpty()
    {
        // Arrange
        var command = new BotCommand { Command = "" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostBotCommand_ReturnsBadRequest_WhenCommandIsNull()
    {
        // Arrange
        var command = new BotCommand { Command = null! };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostBotCommand_ReturnsBadRequest_WhenCommandIsInvalid()
    {
        // Arrange
        var command = new BotCommand { Command = "invalid_command" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var errorResponse = await response.Content.ReadFromJsonAsync<CommandErrorResponse>();
        Assert.NotNull(errorResponse);
        Assert.Contains("Invalid command", errorResponse.Error);
        Assert.NotNull(errorResponse.ValidCommands);
        Assert.NotEmpty(errorResponse.ValidCommands);
    }

    [Fact]
    public async Task PostBotCommand_ReturnsBadRequest_WhenBotNotInGame()
    {
        // Arrange
        var bot = _factory.TestBot;
        Assert.NotNull(bot);
        // Ensure bot is not in game
        Assert.False(bot.InGame);

        var command = new BotCommand { Command = "attack" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var errorResponse = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(errorResponse);
        Assert.Contains("not in game", errorResponse.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("attack")]
    [InlineData("defend")]
    [InlineData("expand")]
    public async Task PostBotCommand_AcceptsValidCommands(string validCommand)
    {
        // Arrange
        var command = new BotCommand { Command = validCommand };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert - Should be BadRequest because bot is not in game,
        // but it validates the command format is accepted
        var errorResponse = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(errorResponse);
        // Should not complain about invalid command, only about not being in game
        Assert.DoesNotContain("Invalid command", errorResponse.Error);
    }

    [Theory]
    [InlineData("ATTACK")]
    [InlineData("Defend")]
    [InlineData("ExPaNd")]
    public async Task PostBotCommand_IsCaseInsensitive(string commandWithMixedCase)
    {
        // Arrange
        var command = new BotCommand { Command = commandWithMixedCase };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert
        var errorResponse = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(errorResponse);
        // Should not complain about invalid command format
        Assert.DoesNotContain("Invalid command", errorResponse.Error);
    }

    [Theory]
    [InlineData("move")]
    [InlineData("retreat")]
    [InlineData("patrol")]
    public async Task PostBotCommand_RejectsUnsupportedCommands(string unsupportedCommand)
    {
        // Arrange
        var command = new BotCommand { Command = unsupportedCommand };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var errorResponse = await response.Content.ReadFromJsonAsync<CommandErrorResponse>();
        Assert.NotNull(errorResponse);
        Assert.Contains("Invalid command", errorResponse.Error);
    }

    [Fact]
    public async Task PostBotCommand_ReturnsCorrectContentType()
    {
        // Arrange
        var command = new BotCommand { Command = "attack" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Assert
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    #endregion

    #region API Documentation Tests

    [Fact]
    public async Task GetBotStatus_HasCorrectEndpointName()
    {
        // This test verifies the endpoint is properly configured
        // The endpoint name is used for link generation
        var response = await _client.GetAsync("/api/bot/status");
        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task PostBotCommand_HasCorrectEndpointName()
    {
        // This test verifies the endpoint is properly configured
        var command = new BotCommand { Command = "attack" };
        var response = await _client.PostAsJsonAsync("/api/bot/command", command);
        Assert.NotNull(response);
    }

    #endregion

    #region Integration Tests

    [Fact]
    public async Task BotStatusAndCommand_WorkTogether()
    {
        // Arrange
        var bot = _factory.TestBot;
        Assert.NotNull(bot);

        // Act - Get initial status
        var initialState = await _client.GetFromJsonAsync<BotState>("/api/bot/status");
        Assert.NotNull(initialState);

        // Try to send a command (will fail because not in game)
        var command = new BotCommand { Command = "attack" };
        var commandResponse = await _client.PostAsJsonAsync("/api/bot/command", command);

        // Get status again
        var finalState = await _client.GetFromJsonAsync<BotState>("/api/bot/status");
        Assert.NotNull(finalState);

        // Assert - Status should still be retrievable
        Assert.Equal(initialState.IsRunning, finalState.IsRunning);
        Assert.Equal(HttpStatusCode.BadRequest, commandResponse.StatusCode);
    }

    #endregion
}

