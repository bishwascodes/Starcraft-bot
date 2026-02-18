using Moq;
using Xunit;

namespace Test;

/// <summary>
/// Unit tests for HistoryViewModel (Part of 2 points for ViewModels)
/// Tests data loading, refresh, online/offline status
/// </summary>
public class HistoryViewModelTests
{
    private readonly Mock<ISimpleMatchRepository> _mockRepository;
    private readonly HistoryViewModel _viewModel;

    public HistoryViewModelTests()
    {
        _mockRepository = new Mock<ISimpleMatchRepository>();
        _viewModel = new HistoryViewModel(_mockRepository.Object);
    }

    [Fact]
    public async Task LoadAsync_ShouldLoadMatchesFromRepository()
    {
        // Arrange
        var matches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Terran", Result = "Win", StartTime = DateTime.Now },
            new MatchModel { Id = 2, Race = "Protoss", Result = "Loss", StartTime = DateTime.Now.AddHours(-1) }
        };
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(matches);
        _mockRepository.Setup(x => x.IsOnline).Returns(true);

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(2, _viewModel.Matches.Count);
        Assert.False(_viewModel.IsRefreshing);
        Assert.False(_viewModel.HasNoMatches);
        _mockRepository.Verify(x => x.GetMatchesAsync(false), Times.Once);
    }

    [Fact]
    public async Task RefreshAsync_ShouldForceRefreshFromApi()
    {
        // Arrange
        var matches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Zerg", Result = "Win", StartTime = DateTime.Now }
        };
        _mockRepository.Setup(x => x.GetMatchesAsync(true)).ReturnsAsync(matches);
        _mockRepository.Setup(x => x.IsOnline).Returns(true);

        // Act
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        // Assert
        Assert.Single(_viewModel.Matches);
        Assert.False(_viewModel.IsRefreshing);
        _mockRepository.Verify(x => x.GetMatchesAsync(true), Times.Once);
    }

    [Fact]
    public async Task LoadAsync_WhenNoMatches_ShouldSetHasNoMatchesTrue()
    {
        // Arrange
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(new List<MatchModel>());
        _mockRepository.Setup(x => x.IsOnline).Returns(true);

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.Empty(_viewModel.Matches);
        Assert.True(_viewModel.HasNoMatches);
    }

    [Fact]
    public async Task LoadAsync_WhenOffline_ShouldShowOfflineStatus()
    {
        // Arrange
        var matches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Terran", Result = "Win", StartTime = DateTime.Now }
        };
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(matches);
        _mockRepository.Setup(x => x.IsOnline).Returns(false);
        _mockRepository.Setup(x => x.LastSyncTime).Returns(DateTime.Now.AddHours(-1));

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.False(_viewModel.IsOnline);
        Assert.Contains("Offline", _viewModel.StatusMessage);
    }

    [Fact]
    public async Task LoadAsync_WhenOnline_ShouldShowOnlineStatus()
    {
        // Arrange
        var matches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Protoss", Result = "Loss", StartTime = DateTime.Now }
        };
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(matches);
        _mockRepository.Setup(x => x.IsOnline).Returns(true);

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.True(_viewModel.IsOnline);
        Assert.Contains("Online", _viewModel.StatusMessage);
    }

    [Fact]
    public async Task LoadAsync_ShouldLimitTo50Matches()
    {
        // Arrange - Create 100 matches
        var matches = Enumerable.Range(1, 100)
            .Select(i => new MatchModel 
            { 
                Id = i, 
                Race = "Terran", 
                Result = "Win", 
                StartTime = DateTime.Now.AddHours(-i) 
            })
            .ToList();
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(matches);
        _mockRepository.Setup(x => x.IsOnline).Returns(true);

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(50, _viewModel.Matches.Count); // Should limit to 50 most recent
    }

    [Fact]
    public async Task LoadAsync_WhenExceptionOccurs_ShouldSetErrorMessage()
    {
        // Arrange
        _mockRepository.Setup(x => x.GetMatchesAsync(false))
            .ThrowsAsync(new Exception("Test error"));

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.Contains("Error", _viewModel.StatusMessage);
        Assert.True(_viewModel.HasNoMatches);
        Assert.False(_viewModel.IsRefreshing);
    }
}
