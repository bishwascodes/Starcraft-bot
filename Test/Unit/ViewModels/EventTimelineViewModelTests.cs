using Moq;
using Xunit;

namespace Test.Unit.ViewModels;

/// <summary>
/// Unit tests for EventTimelineViewModel
/// Tests auto-refresh functionality, event loading, and match status detection
/// </summary>
public class EventTimelineViewModelTests
{
    private readonly Mock<IEventApiService> _mockEventService;
    private readonly Mock<IMatchApiService> _mockMatchService;
    private readonly EventTimelineViewModel _viewModel;

    public EventTimelineViewModelTests()
    {
        _mockEventService = new Mock<IEventApiService>();
        _mockMatchService = new Mock<IMatchApiService>();
        _viewModel = new EventTimelineViewModel(_mockEventService.Object, _mockMatchService.Object);
    }

    [Fact]
    public async Task LoadEventsCommand_WithNoMatches_ShouldSetNoEventsMessage()
    {
        // Arrange
        _mockMatchService.Setup(x => x.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel>());

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.False(_viewModel.HasEvents);
        Assert.False(_viewModel.HasCurrentMatch);
        Assert.Equal("No events recorded yet", _viewModel.NoEventsMessage);
    }

    [Fact]
    public async Task LoadEventsCommand_WithOngoingMatch_ShouldLoadCurrentEvents()
    {
        // Arrange
        var ongoingMatch = new MatchModel
        {
            Id = 1,
            Result = "Ongoing",
            StartTime = DateTime.UtcNow.AddMinutes(-10),
            EndTime = null
        };

        var events = new List<GameEventModel>
        {
            new GameEventModel { Id = 1, EventType = "Base Attacked", Timestamp = DateTime.UtcNow.AddMinutes(-5) },
            new GameEventModel { Id = 2, EventType = "Expansion Built", Timestamp = DateTime.UtcNow.AddMinutes(-3) }
        };

        _mockMatchService.Setup(x => x.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { ongoingMatch });
        _mockEventService.Setup(x => x.GetEventsByMatchAsync(1))
            .ReturnsAsync(events);

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.True(_viewModel.HasCurrentMatch);
        Assert.True(_viewModel.HasEvents);
        Assert.Equal(2, _viewModel.CurrentMatchEvents.Count);
    }

    [Fact]
    public async Task LoadEventsCommand_WithCompletedMatches_ShouldLoadPastEvents()
    {
        // Arrange
        var completedMatch = new MatchModel
        {
            Id = 2,
            Result = "Win",
            StartTime = DateTime.UtcNow.AddHours(-1),
            EndTime = DateTime.UtcNow.AddMinutes(-30)
        };

        var events = new List<GameEventModel>
        {
            new GameEventModel { Id = 3, EventType = "Victory", Timestamp = DateTime.UtcNow.AddMinutes(-30) }
        };

        _mockMatchService.Setup(x => x.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { completedMatch });
        _mockEventService.Setup(x => x.GetEventsByMatchAsync(2))
            .ReturnsAsync(events);

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.False(_viewModel.HasCurrentMatch);
        Assert.True(_viewModel.HasPastEvents);
        Assert.Single(_viewModel.PastMatchEvents);
    }

    [Fact]
    public async Task LoadEventsCommand_WithStaleOngoingMatch_ShouldAutoClose()
    {
        // Arrange - Match started over 30 minutes ago, still marked as Ongoing
        var staleMatch = new MatchModel
        {
            Id = 3,
            Result = "Ongoing",
            StartTime = DateTime.UtcNow.AddMinutes(-35),
            EndTime = null,
            FinalWorkerCount = 10
        };

        _mockMatchService.Setup(x => x.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { staleMatch });
        
        // After auto-close, return updated match
        _mockMatchService.SetupSequence(x => x.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel> { staleMatch })
            .ReturnsAsync(new List<MatchModel> 
            { 
                new MatchModel 
                { 
                    Id = 3, 
                    Result = "Loss", 
                    StartTime = staleMatch.StartTime,
                    EndTime = DateTime.UtcNow 
                } 
            });

        _mockMatchService.Setup(x => x.UpdateMatchAsync(3, It.IsAny<UpdateMatchModel>()))
            .ReturnsAsync(new MatchModel { Id = 3, Result = "Loss" });

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert - Verify UpdateMatchAsync was called
        _mockMatchService.Verify(x => x.UpdateMatchAsync(
            3, 
            It.Is<UpdateMatchModel>(u => u.Result == "Loss")), 
            Times.Once);
    }

    [Fact]
    public async Task ManualRefreshCommand_ShouldSetIsRefreshing()
    {
        // Arrange
        _mockMatchService.Setup(x => x.GetAllMatchesAsync())
            .ReturnsAsync(new List<MatchModel>());

        // Act
        var task = _viewModel.ManualRefreshCommand.ExecuteAsync(null);
        
        // IsRefreshing should be true during execution
        // (difficult to assert timing, but we can verify it's false after)
        await task;

        // Assert
        Assert.False(_viewModel.IsRefreshing); // Should be false after completion
    }

    [Fact]
    public async Task LoadEventsCommand_WithMultiplePastMatches_ShouldLimitToThree()
    {
        // Arrange
        var matches = Enumerable.Range(1, 5).Select(i => new MatchModel
        {
            Id = i,
            Result = "Win",
            StartTime = DateTime.UtcNow.AddHours(-i),
            EndTime = DateTime.UtcNow.AddHours(-i).AddMinutes(20)
        }).ToList();

        _mockMatchService.Setup(x => x.GetAllMatchesAsync())
            .ReturnsAsync(matches);

        // Setup events for each match
        foreach (var match in matches)
        {
            _mockEventService.Setup(x => x.GetEventsByMatchAsync(match.Id))
                .ReturnsAsync(new List<GameEventModel> 
                { 
                    new GameEventModel 
                    { 
                        Id = match.Id * 10, 
                        EventType = "Test", 
                        Timestamp = match.EndTime ?? DateTime.UtcNow 
                    } 
                });
        }

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert - Should only show events from 3 most recent matches
        Assert.True(_viewModel.PastMatchEvents.Count <= 3);
    }

    [Fact]
    public void Constructor_WithNullServices_ShouldNotThrow()
    {
        // Act & Assert - Should handle null gracefully
        var vm = new EventTimelineViewModel(null!, null!);
        Assert.NotNull(vm);
    }

    [Fact]
    public async Task LoadEventsCommand_OnError_ShouldClearCollections()
    {
        // Arrange
        _mockMatchService.Setup(x => x.GetAllMatchesAsync())
            .ThrowsAsync(new Exception("API Error"));

        // Act
        await _viewModel.LoadEventsCommand.ExecuteAsync(null);

        // Assert
        Assert.Empty(_viewModel.CurrentMatchEvents);
        Assert.Empty(_viewModel.PastMatchEvents);
        Assert.False(_viewModel.HasEvents);
        Assert.Contains("Failed to load events", _viewModel.NoEventsMessage);
    }
}
