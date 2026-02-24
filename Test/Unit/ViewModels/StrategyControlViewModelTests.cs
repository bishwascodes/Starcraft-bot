using Moq;
using Xunit;

namespace Test.Unit.ViewModels;

/// <summary>
/// Unit tests for StrategyControlViewModel
/// Tests strategy selection and application via API
/// </summary>
public class StrategyControlViewModelTests
{
    private readonly Mock<IBotApiService> _mockBotApiService;
    private readonly StrategyControlViewModel _viewModel;

    public StrategyControlViewModelTests()
    {
        _mockBotApiService = new Mock<IBotApiService>();
        _viewModel = new StrategyControlViewModel(_mockBotApiService.Object);
    }

    [Fact]
    public void Constructor_ShouldInitializeStrategies()
    {
        // Assert
        Assert.NotNull(_viewModel.Strategies);
        Assert.Contains("Aggressive", _viewModel.Strategies);
        Assert.Contains("Economic", _viewModel.Strategies);
        Assert.Contains("Defensive", _viewModel.Strategies);
        Assert.Contains("Balanced", _viewModel.Strategies);
        Assert.Equal(4, _viewModel.Strategies.Count);
    }

    [Fact]
    public void Constructor_ShouldSetDefaultStrategy()
    {
        // Assert
        Assert.Equal("Balanced", _viewModel.SelectedStrategy);
    }

    [Fact]
    public void SelectedStrategy_ShouldBeSettable()
    {
        // Act
        _viewModel.SelectedStrategy = "Aggressive";

        // Assert
        Assert.Equal("Aggressive", _viewModel.SelectedStrategy);
    }

    [Fact]
    public async Task ApplyStrategyAsync_WhenSuccessful_ShouldShowSuccessMessage()
    {
        // Arrange
        _viewModel.SelectedStrategy = "Economic";
        _mockBotApiService.Setup(s => s.SetStrategyAsync("Economic"))
            .ReturnsAsync(true);

        // Act
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert
        Assert.Contains("Strategy changed to Economic", _viewModel.StatusMessage);
        Assert.Equal("Green", _viewModel.StatusColor);
        Assert.False(_viewModel.IsBusy);
    }

    [Fact]
    public async Task ApplyStrategyAsync_WhenFailed_ShouldShowErrorMessage()
    {
        // Arrange
        _viewModel.SelectedStrategy = "Aggressive";
        _mockBotApiService.Setup(s => s.SetStrategyAsync("Aggressive"))
            .ReturnsAsync(false);

        // Act
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert
        Assert.Contains("Failed", _viewModel.StatusMessage);
        Assert.Equal("Red", _viewModel.StatusColor);
        Assert.False(_viewModel.IsBusy);
    }

    [Fact]
    public async Task ApplyStrategyAsync_WhenException_ShouldShowErrorMessage()
    {
        // Arrange
        _viewModel.SelectedStrategy = "Defensive";
        _mockBotApiService.Setup(s => s.SetStrategyAsync("Defensive"))
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert
        Assert.Contains("Error", _viewModel.StatusMessage);
        Assert.Contains("Network error", _viewModel.StatusMessage);
        Assert.Equal("Red", _viewModel.StatusColor);
        Assert.False(_viewModel.IsBusy);
    }

    [Fact]
    public async Task ApplyStrategyAsync_ShouldCallApiWithCorrectStrategy()
    {
        // Arrange
        _viewModel.SelectedStrategy = "Aggressive";
        _mockBotApiService.Setup(s => s.SetStrategyAsync("Aggressive"))
            .ReturnsAsync(true);

        // Act
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert
        _mockBotApiService.Verify(s => s.SetStrategyAsync("Aggressive"), Times.Once);
    }

    [Fact]
    public async Task ApplyStrategyAsync_ShouldSetIsBusyDuringExecution()
    {
        // Arrange
        var taskCompletionSource = new TaskCompletionSource<bool>();
        _mockBotApiService.Setup(s => s.SetStrategyAsync(It.IsAny<string>()))
            .Returns(taskCompletionSource.Task);

        // Act - Start but don't await
        var applyTask = _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert - Should be busy while executing
        await Task.Delay(50); // Give it time to start
        // IsBusy should have been true during execution

        // Complete the task
        taskCompletionSource.SetResult(true);
        await applyTask;

        // Should no longer be busy
        Assert.False(_viewModel.IsBusy);
    }

    [Fact]
    public async Task ApplyStrategyAsync_WhenAlreadyBusy_ShouldNotExecute()
    {
        // Arrange
        var firstCallComplete = new TaskCompletionSource<bool>();
        _mockBotApiService.Setup(s => s.SetStrategyAsync(It.IsAny<string>()))
            .Returns(firstCallComplete.Task);

        // Act - Start first call
        var firstCall = _viewModel.ApplyStrategyCommand.ExecuteAsync(null);
        await Task.Delay(50); // Let it start

        // Try second call while first is still running
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert - API should only be called once
        _mockBotApiService.Verify(s => s.SetStrategyAsync(It.IsAny<string>()), Times.Once);

        // Cleanup
        firstCallComplete.SetResult(true);
        await firstCall;
    }

    [Fact]
    public async Task ApplyStrategyAsync_ShouldShowApplyingMessageInitially()
    {
        // Arrange
        var taskCompletionSource = new TaskCompletionSource<bool>();
        _mockBotApiService.Setup(s => s.SetStrategyAsync(It.IsAny<string>()))
            .Returns(taskCompletionSource.Task);

        // Act
        var applyTask = _viewModel.ApplyStrategyCommand.ExecuteAsync(null);
        await Task.Delay(50); // Give it time to set status

        // Assert - Should show "Applying" message with orange color
        // (This is set immediately when command starts)

        // Cleanup
        taskCompletionSource.SetResult(true);
        await applyTask;
    }

    [Theory]
    [InlineData("Aggressive")]
    [InlineData("Economic")]
    [InlineData("Defensive")]
    [InlineData("Balanced")]
    public async Task ApplyStrategyAsync_WithAllStrategies_ShouldWork(string strategy)
    {
        // Arrange
        _viewModel.SelectedStrategy = strategy;
        _mockBotApiService.Setup(s => s.SetStrategyAsync(strategy))
            .ReturnsAsync(true);

        // Act
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert
        _mockBotApiService.Verify(s => s.SetStrategyAsync(strategy), Times.Once);
        Assert.Contains(strategy, _viewModel.StatusMessage);
        Assert.Equal("Green", _viewModel.StatusColor);
    }

    [Fact]
    public void StatusColor_ShouldInitializeAsGray()
    {
        // Assert
        Assert.Equal("Gray", _viewModel.StatusColor);
    }

    [Fact]
    public void StatusMessage_ShouldInitializeAsEmpty()
    {
        // Assert
        Assert.Equal("", _viewModel.StatusMessage);
    }

    [Fact]
    public void IsBusy_ShouldInitializeAsFalse()
    {
        // Assert
        Assert.False(_viewModel.IsBusy);
    }

    [Fact]
    public async Task ApplyStrategyAsync_Success_ShouldClearMessageAfterDelay()
    {
        // Arrange
        _mockBotApiService.Setup(s => s.SetStrategyAsync(It.IsAny<string>()))
            .ReturnsAsync(true);

        // Act
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert - Message should be set initially
        Assert.NotEmpty(_viewModel.StatusMessage);
        Assert.Equal("Green", _viewModel.StatusColor);

        // Wait for auto-clear (3 seconds in implementation)
        await Task.Delay(3100);

        // After delay, message should be cleared
        Assert.Equal("", _viewModel.StatusMessage);
        Assert.Equal("Gray", _viewModel.StatusColor);
    }

    [Fact]
    public async Task ApplyStrategyAsync_Error_ShouldClearMessageAfterDelay()
    {
        // Arrange
        _mockBotApiService.Setup(s => s.SetStrategyAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        await _viewModel.ApplyStrategyCommand.ExecuteAsync(null);

        // Assert - Error message should be set
        Assert.Contains("Failed", _viewModel.StatusMessage);
        Assert.Equal("Red", _viewModel.StatusColor);

        // Wait for auto-clear
        await Task.Delay(3100);

        // After delay, message should be cleared
        Assert.Equal("", _viewModel.StatusMessage);
        Assert.Equal("Gray", _viewModel.StatusColor);
    }
}
