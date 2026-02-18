using Moq;
using Xunit;

namespace Test;

/// <summary>
/// Unit tests for AnalyticsViewModel (Part of 2 points for ViewModels)
/// Tests statistics loading and data validation
/// </summary>
public class AnalyticsViewModelTests
{
    private readonly Mock<ISimpleMatchRepository> _mockRepository;
    private readonly AnalyticsViewModel _viewModel;

    public AnalyticsViewModelTests()
    {
        _mockRepository = new Mock<ISimpleMatchRepository>();
        _viewModel = new AnalyticsViewModel(_mockRepository.Object);
    }

    [Fact]
    public async Task LoadAsync_ShouldLoadStatistics()
    {
        // Arrange
        var stats = new MatchStatisticsModel
        {
            TotalMatches = 10,
            TotalWins = 6,
            TotalLosses = 4,
            WinRate = 60.0,
            AverageDurationSeconds = 300
        };
        _mockRepository.Setup(x => x.GetStatisticsAsync(false)).ReturnsAsync(stats);
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(new List<MatchModel>());

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.NotNull(_viewModel.Statistics);
        Assert.Equal(10, _viewModel.Statistics.TotalMatches);
        Assert.Equal(60.0, _viewModel.Statistics.WinRate);
        Assert.False(_viewModel.IsRefreshing);
    }

    [Fact]
    public async Task LoadAsync_WhenHasData_ShouldSetHasDataTrue()
    {
        // Arrange
        var stats = new MatchStatisticsModel { TotalMatches = 5 };
        var matches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Terran", Result = "Win", StartTime = DateTime.Now }
        };
        _mockRepository.Setup(x => x.GetStatisticsAsync(false)).ReturnsAsync(stats);
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(matches);

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.True(_viewModel.HasData);
    }

    [Fact]
    public async Task LoadAsync_WhenNoData_ShouldSetHasDataFalse()
    {
        // Arrange
        var stats = new MatchStatisticsModel { TotalMatches = 0 };
        _mockRepository.Setup(x => x.GetStatisticsAsync(false)).ReturnsAsync(stats);
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(new List<MatchModel>());

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.False(_viewModel.HasData);
    }

    [Fact]
    public async Task RefreshAsync_ShouldForceRefreshStatistics()
    {
        // Arrange
        var stats = new MatchStatisticsModel
        {
            TotalMatches = 15,
            WinRate = 53.3
        };
        _mockRepository.Setup(x => x.GetStatisticsAsync(true)).ReturnsAsync(stats);
        _mockRepository.Setup(x => x.GetMatchesAsync(true)).ReturnsAsync(new List<MatchModel>());

        // Act
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(15, _viewModel.Statistics.TotalMatches);
        _mockRepository.Verify(x => x.GetStatisticsAsync(true), Times.Once);
        _mockRepository.Verify(x => x.GetMatchesAsync(true), Times.Once);
    }

    [Fact]
    public async Task LoadAsync_WhenExceptionOccurs_ShouldSetHasDataFalse()
    {
        // Arrange
        _mockRepository.Setup(x => x.GetStatisticsAsync(false))
            .ThrowsAsync(new Exception("Test error"));

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.False(_viewModel.HasData);
        Assert.False(_viewModel.IsRefreshing);
    }

    [Fact]
    public async Task LoadAsync_ShouldCalculateCorrectStatistics()
    {
        // Arrange
        var stats = new MatchStatisticsModel
        {
            TotalMatches = 20,
            TotalWins = 12,
            TotalLosses = 8,
            WinRate = 60.0,
            AverageDurationSeconds = 420,
            AverageFinalWorkers = 45.5,
            AverageFinalMilitary = 30.2
        };
        _mockRepository.Setup(x => x.GetStatisticsAsync(false)).ReturnsAsync(stats);
        _mockRepository.Setup(x => x.GetMatchesAsync(false)).ReturnsAsync(new List<MatchModel>());

        // Act
        await _viewModel.LoadCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(12, _viewModel.Statistics.TotalWins);
        Assert.Equal(8, _viewModel.Statistics.TotalLosses);
        Assert.Equal(60.0, _viewModel.Statistics.WinRate);
        Assert.Equal(420, _viewModel.Statistics.AverageDurationSeconds);
        Assert.Equal(45.5, _viewModel.Statistics.AverageFinalWorkers);
    }
}
