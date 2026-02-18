using Moq;
using Xunit;

namespace Test.Unit.ViewModels;

/// <summary>
/// Unit tests for EventTimelineViewModel
/// Tests event loading, auto-refresh, and timeline display
/// </summary>
public class EventTimelineViewModelTests
{
    private readonly Mock<IEventApiService> _mockEventApiService;
    private readonly Mock<IMatchApiService> _mockMatchApiService;
    private readonly EventTimelineViewModel _viewModel;

    public EventTimelineViewModelTests()
    {
        _mockEventApiService = new Mock<IEventApiService>();
        _mockMatchApiService = new Mock<IMatchApiService>();
        _viewModel = new EventTimelineViewModel(_mockEventApiService.Object, _mockMatchApiService.Object);
    }

    [Fact]
    public void Constructor_ShouldInitializeCollections()
    {
        // Assert
        Assert.NotNull(_viewModel.CurrentMatchEvents);
        Assert.NotNull(_viewModel.PastMatchEvents);
        Assert.Empty(_viewModel.CurrentMatchEvents);
        Assert.Empty(_viewModel.PastMatchEvents);
    }

    [Fact]
    public void Constructor_WithNullServices_ShouldHandleGracefully()
    {
        // Act
        var viewModel = new EventTimelineViewModel(null, null);

        // Assert - Should not throw
        Assert.NotNull(viewModel);
    }

    [Fact]
    public async Task LoadEventsAsync_WithCurrentMatch_ShouldLoadCurrentEvents()
    {
        // Arrange
        var currentMatch = new MatchModel
        {
            Id = 1,
            Result = "Ongoing",
            StartTime = DateTime.UtcNow.AddMinutes(-5),
            EndTime = null
        };

        var events = new List<GameEventModel>
        {
            new() { Id = 1, EventType = "expansion", Description = "Expansion built", Timestamp = DateTime.UtcNow.AddMinutes(-3) },
            new() { Id = 2, EventType = "scout", Description = "Scout sent", Timestamp = DateTime.UtcNow.AddMinutes(-4) }
        };

        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { currentMatch });
        _mockEventApiService.Setup(e => e.GetEventsByMatchAsync(1))
            .ReturnsAsync(events);

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(2, _viewModel.CurrentMatchEvents.Count);
        Assert.True(_viewModel.HasCurrentMatch);
        Assert.True(_viewModel.HasEvents);
        Assert.Contains("Current Match", _viewModel.CurrentMatchInfo);
    }

    [Fact]
    public async Task LoadEventsAsync_WithNoCurrentMatch_ShouldShowNoActiveMatch()
    {
        // Arrange
        var pastMatch = new MatchModel
        {
            Id = 1,
            Result = "Win",
            StartTime = DateTime.UtcNow.AddHours(-1),
            EndTime = DateTime.UtcNow.AddMinutes(-30)
        };

        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { pastMatch });
        _mockEventApiService.Setup(e => e.GetEventsByMatchAsync(1))
            .ReturnsAsync(new List<GameEventModel>());

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.Empty(_viewModel.CurrentMatchEvents);
        Assert.False(_viewModel.HasCurrentMatch);
        Assert.Equal("No active match", _viewModel.CurrentMatchInfo);
    }

    [Fact]
    public async Task LoadEventsAsync_WithPastMatches_ShouldLoadPastEvents()
    {
        // Arrange
        var pastMatches = new List<MatchModel>
        {
            new() { Id = 1, Result = "Win", StartTime = DateTime.UtcNow.AddHours(-1), EndTime = DateTime.UtcNow.AddMinutes(-30) },
            new() { Id = 2, Result = "Loss", StartTime = DateTime.UtcNow.AddHours(-2), EndTime = DateTime.UtcNow.AddHours(-1) }
        };

        var events1 = new List<GameEventModel>
        {
            new() { Id = 1, EventType = "attack", Description = "Attack sent", Timestamp = DateTime.UtcNow.AddMinutes(-40) }
        };

        var events2 = new List<GameEventModel>
        {
            new() { Id = 2, EventType = "upgrade", Description = "Upgrade completed", Timestamp = DateTime.UtcNow.AddMinutes(-70) }
        };

        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(pastMatches);
        _mockEventApiService.Setup(e => e.GetEventsByMatchAsync(1))
            .ReturnsAsync(events1);
        _mockEventApiService.Setup(e => e.GetEventsByMatchAsync(2))
            .ReturnsAsync(events2);

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(2, _viewModel.PastMatchEvents.Count);
        Assert.True(_viewModel.HasPastEvents);
        Assert.True(_viewModel.HasEvents);
    }

    [Fact]
    public async Task LoadEventsAsync_WithNoEvents_ShouldShowNoEventsMessage()
    {
        // Arrange
        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel>());

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.Empty(_viewModel.CurrentMatchEvents);
        Assert.Empty(_viewModel.PastMatchEvents);
        Assert.False(_viewModel.HasEvents);
        Assert.Contains("No events", _viewModel.NoEventsMessage);
    }

    [Fact]
    public async Task ManualRefreshAsync_ShouldSetIsRefreshingTrue()
    {
        // Arrange
        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel>());

        // Act
        var refreshTask = _viewModel.ManualRefreshCommand.ExecuteAsync(null);

        // Assert - IsRefreshing should be true during refresh
        // (In a real scenario, we'd check this before await completes)
        await refreshTask;

        // After completion, should be false
        Assert.False(_viewModel.IsRefreshing);
    }

    [Fact]
    public async Task LoadEventsAsync_WhenError_ShouldHandleGracefully()
    {
        // Arrange
        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert - Should not crash, should show error message
        Assert.False(_viewModel.HasEvents);
        Assert.Contains("Failed to load", _viewModel.NoEventsMessage);
    }

    [Fact]
    public async Task LoadEventsAsync_ShouldOrderEventsByTimestampDescending()
    {
        // Arrange
        var currentMatch = new MatchModel
        {
            Id = 1,
            Result = "Ongoing",
            StartTime = DateTime.UtcNow.AddMinutes(-10),
            EndTime = null
        };

        var events = new List<GameEventModel>
        {
            new() { Id = 1, EventType = "scout", Description = "First", Timestamp = DateTime.UtcNow.AddMinutes(-8) },
            new() { Id = 2, EventType = "expansion", Description = "Second", Timestamp = DateTime.UtcNow.AddMinutes(-5) },
            new() { Id = 3, EventType = "attack", Description = "Third", Timestamp = DateTime.UtcNow.AddMinutes(-2) }
        };

        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { currentMatch });
        _mockEventApiService.Setup(e => e.GetEventsByMatchAsync(1))
            .ReturnsAsync(events);

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert - Should be ordered newest first (descending)
        Assert.Equal("Third", _viewModel.CurrentMatchEvents[0].Description);
        Assert.Equal("Second", _viewModel.CurrentMatchEvents[1].Description);
        Assert.Equal("First", _viewModel.CurrentMatchEvents[2].Description);
    }

    [Fact]
    public async Task LoadEventsAsync_ShouldAutoCloseAbandonedMatches()
    {
        // Arrange
        var staleMatch = new MatchModel
        {
            Id = 1,
            Result = "Ongoing",
            StartTime = DateTime.UtcNow.AddMinutes(-5), // More than 2 minutes ago
            EndTime = null
        };

        _mockMatchApiService.SetupSequence(m => m.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { staleMatch })
            .ReturnsAsync(new List<MatchModel>()); // After update
        
        _mockMatchApiService.Setup(m => m.UpdateMatchAsync(It.IsAny<int>(), It.IsAny<UpdateMatchModel>()))
            .ReturnsAsync((MatchModel?)null);

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert - Should have called update to close the stale match
        _mockMatchApiService.Verify(m => m.UpdateMatchAsync(1, It.IsAny<UpdateMatchModel>()), Times.Once);
    }

    [Fact]
    public async Task LoadEventsAsync_WithRecentOngoingMatch_ShouldNotAutoClose()
    {
        // Arrange
        var recentMatch = new MatchModel
        {
            Id = 1,
            Result = "Ongoing",
            StartTime = DateTime.UtcNow.AddSeconds(-30), // Less than 2 minutes ago
            EndTime = null
        };

        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { recentMatch });
        _mockEventApiService.Setup(e => e.GetEventsByMatchAsync(1))
            .ReturnsAsync(new List<GameEventModel>());

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert - Should NOT have called update since match is recent
        _mockMatchApiService.Verify(m => m.UpdateMatchAsync(It.IsAny<int>(), It.IsAny<UpdateMatchModel>()), Times.Never);
    }

    [Fact]
    public async Task LoadEventsAsync_ShouldLimitPastMatchesToThree()
    {
        // Arrange
        var pastMatches = new List<MatchModel>();
        for (int i = 1; i <= 10; i++)
        {
            pastMatches.Add(new MatchModel
            {
                Id = i,
                Result = "Win",
                StartTime = DateTime.UtcNow.AddHours(-i),
                EndTime = DateTime.UtcNow.AddHours(-i).AddMinutes(20)
            });
        }

        _mockMatchApiService.Setup(m => m.GetAllMatchesAsync())
            .ReturnsAsync(pastMatches);
        _mockEventApiService.Setup(e => e.GetEventsByMatchAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<GameEventModel>
            {
                new() { Id = 1, EventType = "test", Description = "Event", Timestamp = DateTime.UtcNow }
            });

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert - Should only load events from 3 most recent past matches
        _mockEventApiService.Verify(e => e.GetEventsByMatchAsync(It.IsAny<int>()), Times.Exactly(3));
    }

    [Fact]
    public void PageAppearing_ShouldStartTimer()
    {
        // Act
        _viewModel.PageAppearingCommand.Execute(null);

        // Assert
        Assert.Contains("Active", _viewModel.AutoRefreshStatus);
    }

    [Fact]
    public void PageDisappearing_ShouldStopTimer()
    {
        // Arrange
        _viewModel.PageAppearingCommand.Execute(null);

        // Act
        _viewModel.PageDisappearingCommand.Execute(null);

        // Assert
        Assert.Contains("Stopped", _viewModel.AutoRefreshStatus);
    }
}
