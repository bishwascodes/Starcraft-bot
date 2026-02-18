using Moq;
using Xunit;

namespace Test.Unit.ViewModels;

/// <summary>
/// Unit tests for LiveDashboardViewModel
/// Tests SignalR connection handling and real-time state updates
/// </summary>
public class LiveDashboardViewModelTests
{
    private readonly Mock<ISignalRService> _mockSignalRService;
    private readonly LiveDashboardViewModel _viewModel;

    public LiveDashboardViewModelTests()
    {
        _mockSignalRService = new Mock<ISignalRService>();
        _viewModel = new LiveDashboardViewModel(_mockSignalRService.Object);
    }

    [Fact]
    public void Constructor_ShouldSubscribeToSignalREvents()
    {
        // Assert - Verify event subscriptions were set up
        _mockSignalRService.VerifyAdd(s => s.GameStateReceived += It.IsAny<EventHandler<GameStateModel>>(), Times.Once);
        _mockSignalRService.VerifyAdd(s => s.ConnectionChanged += It.IsAny<EventHandler<bool>>(), Times.Once);
    }

    [Fact]
    public void Constructor_WithNullService_ShouldNotThrow()
    {
        // Act & Assert
        var vm = new LiveDashboardViewModel(null);
        Assert.NotNull(vm);
    }

    [Fact]
    public async Task ConnectCommand_ShouldCallSignalRConnect()
    {
        // Arrange
        _mockSignalRService.Setup(s => s.ConnectAsync()).Returns(Task.CompletedTask);

        // Act
        await _viewModel.ConnectCommand.ExecuteAsync(null);

        // Assert
        _mockSignalRService.Verify(s => s.ConnectAsync(), Times.Once);
    }

    [Fact]
    public async Task DisconnectCommand_ShouldCallSignalRDisconnect()
    {
        // Arrange
        _mockSignalRService.Setup(s => s.DisconnectAsync()).Returns(Task.CompletedTask);

        // Act
        await _viewModel.DisconnectCommand.ExecuteAsync(null);

        // Assert
        _mockSignalRService.Verify(s => s.DisconnectAsync(), Times.Once);
    }

    [Fact]
    public void OnGameStateReceived_ShouldUpdateProperties()
    {
        // Arrange
        var gameState = new GameStateModel
        {
            WorkerCount = 25,
            MilitaryCount = 10,
            Minerals = 500,
            Gas = 250,
            StrategyMode = "Aggressive",
            SupplyUsed = 35,
            SupplyTotal = 50,
            FrameCount = 1000,
            GameTimeSeconds = 120,
            HasExpanded = true,
            EnemyScouted = true
        };

        // Act - Raise the event manually
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState);

        // Assert
        Assert.Equal(25, _viewModel.WorkerCount);
        Assert.Equal(10, _viewModel.MilitaryCount);
        Assert.Equal(500, _viewModel.Minerals);
        Assert.Equal(250, _viewModel.Gas);
        Assert.Equal("Aggressive", _viewModel.StrategyMode);
        Assert.Equal("35/50", _viewModel.Supply);
        Assert.Equal(1000, _viewModel.FrameCount);
        Assert.Equal(120, _viewModel.GameTimeSeconds);
        Assert.True(_viewModel.HasExpanded);
        Assert.True(_viewModel.EnemyScouted);
        Assert.Equal("Yes", _viewModel.ExpandedText);
        Assert.Equal("Yes", _viewModel.ScoutedText);
    }

    [Fact]
    public void OnGameStateReceived_WithNoExpansion_ShouldSetCorrectText()
    {
        // Arrange
        var gameState = new GameStateModel
        {
            HasExpanded = false,
            EnemyScouted = false
        };

        // Act
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState);

        // Assert
        Assert.False(_viewModel.HasExpanded);
        Assert.False(_viewModel.EnemyScouted);
        Assert.Equal("No", _viewModel.ExpandedText);
        Assert.Equal("No", _viewModel.ScoutedText);
    }

    [Fact]
    public void OnConnectionChanged_WhenConnected_ShouldUpdateStatus()
    {
        // Act - Raise connection changed event with connected = true
        _mockSignalRService.Raise(s => s.ConnectionChanged += null, _mockSignalRService.Object, true);

        // Assert
        Assert.True(_viewModel.IsConnected);
        Assert.Equal("Connected", _viewModel.ConnectionStatus);
        Assert.Equal("Green", _viewModel.ConnectionColor);
    }

    [Fact]
    public void OnConnectionChanged_WhenDisconnected_ShouldUpdateStatus()
    {
        // Act - Raise connection changed event with connected = false
        _mockSignalRService.Raise(s => s.ConnectionChanged += null, _mockSignalRService.Object, false);

        // Assert
        Assert.False(_viewModel.IsConnected);
        Assert.Equal("Disconnected", _viewModel.ConnectionStatus);
        Assert.Equal("Red", _viewModel.ConnectionColor);
    }

    [Fact]
    public void GameTimeFormatting_ShouldDisplayCorrectly()
    {
        // Arrange - Test different time values
        var gameStates = new[]
        {
            new { Seconds = 65, Expected = "1:05" },
            new { Seconds = 125, Expected = "2:05" },
            new { Seconds = 600, Expected = "10:00" },
            new { Seconds = 45, Expected = "0:45" }
        };

        foreach (var testCase in gameStates)
        {
            // Act
            var gameState = new GameStateModel { GameTimeSeconds = testCase.Seconds };
            _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState);

            // Assert
            Assert.Equal(testCase.Expected, _viewModel.GameTime);
        }
    }

    [Fact]
    public async Task PageDisappearing_ShouldDisconnectSignalR()
    {
        // Arrange
        _mockSignalRService.Setup(s => s.DisconnectAsync()).Returns(Task.CompletedTask);

        // Act
        await _viewModel.PageDisappearingCommand.ExecuteAsync(null);

        // Assert
        _mockSignalRService.Verify(s => s.DisconnectAsync(), Times.Once);
    }
}
