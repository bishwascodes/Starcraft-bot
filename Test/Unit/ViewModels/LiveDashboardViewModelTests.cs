using Moq;
using Xunit;

namespace Test.Unit.ViewModels;

/// <summary>
/// Unit tests for LiveDashboardViewModel
/// Tests real-time SignalR connection and game state updates
/// </summary>
public class LiveDashboardViewModelTests
{
    private readonly Mock<ISignalRService> _mockSignalRService;
    private readonly Mock<IMatchApiService> _mockMatchApiService;
    private readonly LiveDashboardViewModel _viewModel;

    public LiveDashboardViewModelTests()
    {
        _mockSignalRService = new Mock<ISignalRService>();
        _mockMatchApiService = new Mock<IMatchApiService>();
        _viewModel = new LiveDashboardViewModel(_mockSignalRService.Object, _mockMatchApiService.Object);
    }

    [Fact]
    public void Constructor_ShouldSubscribeToEvents()
    {
        // Arrange & Act - Constructor already called in setup

        // Assert
        _mockSignalRService.VerifyAdd(s => s.GameStateReceived += It.IsAny<EventHandler<GameStateModel>>(), Times.Once);
        _mockSignalRService.VerifyAdd(s => s.ConnectionChanged += It.IsAny<EventHandler<bool>>(), Times.Once);
    }

    [Fact]
    public void Constructor_WithNullService_ShouldHandleGracefully()
    {
        // Act - Create with null service
        var viewModel = new LiveDashboardViewModel(null, _mockMatchApiService.Object);

        // Assert - Should not throw, constructor handles null
        Assert.NotNull(viewModel);
    }

    [Fact]
    public async Task PageAppearingAsync_ShouldConnectToSignalR()
    {
        // Arrange
        _mockSignalRService.Setup(s => s.ConnectAsync()).Returns(Task.CompletedTask);

        // Act
        await _viewModel.PageAppearingCommand.ExecuteAsync(null);

        // Assert
        _mockSignalRService.Verify(s => s.ConnectAsync(), Times.Once);
    }

    [Fact]
    public async Task PageDisappearingAsync_ShouldDisconnectFromSignalR()
    {
        // Arrange
        _mockSignalRService.Setup(s => s.DisconnectAsync()).Returns(Task.CompletedTask);

        // Act
        await _viewModel.PageDisappearingCommand.ExecuteAsync(null);

        // Assert
        _mockSignalRService.Verify(s => s.DisconnectAsync(), Times.Once);
    }

    [Fact]
    public void OnGameStateReceived_ShouldUpdateAllProperties()
    {
        // Arrange
        var gameState = new GameStateModel
        {
            WorkerCount = 20,
            MilitaryCount = 15,
            Minerals = 500,
            Gas = 250,
            StrategyMode = "Aggressive",
            SupplyUsed = 45,
            SupplyTotal = 50,
            FrameCount = 1000,
            GameTimeSeconds = 120,
            HasExpanded = true,
            EnemyScouted = true
        };

        // Act - Simulate event raised by SignalR service
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState);

        // Give UI thread time to update (in real app, MainThread.BeginInvokeOnMainThread would be used)
        Thread.Sleep(100);

        // Assert
        Assert.Equal(20, _viewModel.WorkerCount);
        Assert.Equal(15, _viewModel.MilitaryCount);
        Assert.Equal(500, _viewModel.Minerals);
        Assert.Equal(250, _viewModel.Gas);
        Assert.Equal("Aggressive", _viewModel.StrategyMode);
        Assert.Equal("45/50", _viewModel.Supply);
        Assert.Equal(1000, _viewModel.FrameCount);
        Assert.Equal(120, _viewModel.GameTimeSeconds);
        Assert.Equal("2:00", _viewModel.GameTime);
        Assert.True(_viewModel.HasExpanded);
        Assert.True(_viewModel.EnemyScouted);
        Assert.Equal("Yes", _viewModel.ExpandedText);
        Assert.Equal("Yes", _viewModel.ScoutedText);
    }

    [Fact]
    public void OnGameStateReceived_WithZeroFrame_ShouldNotMarkGameActive()
    {
        // Arrange
        var gameState = new GameStateModel
        {
            FrameCount = 0,
            WorkerCount = 0,
            MilitaryCount = 0
        };

        // Act
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState);
        Thread.Sleep(100);

        // Assert - Status should remain waiting since frame count is 0
        Assert.Contains("Waiting", _viewModel.ConnectionStatus);
    }

    [Fact]
    public void OnGameStateReceived_WithIncreasingFrames_ShouldMarkGameActive()
    {
        // Arrange
        var gameState1 = new GameStateModel { FrameCount = 100 };
        var gameState2 = new GameStateModel { FrameCount = 200 };

        // Act
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState1);
        Thread.Sleep(100);
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState2);
        Thread.Sleep(100);

        // Assert - Should show game is active when frames are increasing
        Assert.Contains("Game Active", _viewModel.ConnectionStatus);
    }

    [Fact]
    public void OnConnectionChanged_Connected_ShouldUpdateStatus()
    {
        // Arrange & Act
        _mockSignalRService.Raise(s => s.ConnectionChanged += null, _mockSignalRService.Object, true);
        Thread.Sleep(100);

        // Assert
        Assert.True(_viewModel.IsConnected);
        Assert.Contains("Connected", _viewModel.ConnectionStatus);
    }

    [Fact]
    public void OnConnectionChanged_Disconnected_ShouldUpdateStatus()
    {
        // Arrange & Act
        _mockSignalRService.Raise(s => s.ConnectionChanged += null, _mockSignalRService.Object, false);
        Thread.Sleep(100);

        // Assert
        Assert.False(_viewModel.IsConnected);
        Assert.Contains("Disconnected", _viewModel.ConnectionStatus);
    }

    [Fact]
    public void GameTimeFormat_ShouldFormatCorrectly()
    {
        // Arrange - Test various game times
        var testCases = new[]
        {
            (seconds: 0, expected: "0:00"),
            (seconds: 30, expected: "0:30"),
            (seconds: 60, expected: "1:00"),
            (seconds: 125, expected: "2:05"),
            (seconds: 3665, expected: "61:05")
        };

        foreach (var testCase in testCases)
        {
            // Act
            var gameState = new GameStateModel { GameTimeSeconds = testCase.seconds };
            _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState);
            Thread.Sleep(50);

            // Assert
            Assert.Equal(testCase.expected, _viewModel.GameTime);
        }
    }

    [Fact]
    public void ExpandedText_ShouldReflectHasExpandedValue()
    {
        // Test expanded = false
        var gameState1 = new GameStateModel { HasExpanded = false };
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState1);
        Thread.Sleep(100);
        Assert.Equal("No", _viewModel.ExpandedText);

        // Test expanded = true
        var gameState2 = new GameStateModel { HasExpanded = true };
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState2);
        Thread.Sleep(100);
        Assert.Equal("Yes", _viewModel.ExpandedText);
    }

    [Fact]
    public void ScoutedText_ShouldReflectEnemyScoutedValue()
    {
        // Test scouted = false
        var gameState1 = new GameStateModel { EnemyScouted = false };
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState1);
        Thread.Sleep(100);
        Assert.Equal("No", _viewModel.ScoutedText);

        // Test scouted = true
        var gameState2 = new GameStateModel { EnemyScouted = true };
        _mockSignalRService.Raise(s => s.GameStateReceived += null, _mockSignalRService.Object, gameState2);
        Thread.Sleep(100);
        Assert.Equal("Yes", _viewModel.ScoutedText);
    }

    [Fact]
    public async Task ConnectCommand_ShouldCallConnectAsync()
    {
        // Arrange
        _mockSignalRService.Setup(s => s.ConnectAsync()).Returns(Task.CompletedTask);

        // Act
        await _viewModel.ConnectCommand.ExecuteAsync(null);

        // Assert
        _mockSignalRService.Verify(s => s.ConnectAsync(), Times.Once);
    }

    [Fact]
    public async Task DisconnectCommand_ShouldCallDisconnectAsync()
    {
        // Arrange
        _mockSignalRService.Setup(s => s.DisconnectAsync()).Returns(Task.CompletedTask);

        // Act
        await _viewModel.DisconnectCommand.ExecuteAsync(null);

        // Assert
        _mockSignalRService.Verify(s => s.DisconnectAsync(), Times.Once);
    }
}
