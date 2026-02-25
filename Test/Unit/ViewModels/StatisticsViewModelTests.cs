using Moq;
using Xunit;

namespace Test;

/// <summary>
/// Unit tests for the AnalyticsViewModel (Statistics page).
/// All tests verify that data returned by the repository is mapped
/// correctly to the display values exposed by the ViewModel.
/// </summary>
public class StatisticsViewModelTests
{
    private readonly Mock<ISimpleMatchRepository> _mockRepository;
    private readonly AnalyticsViewModel _viewModel;

    public StatisticsViewModelTests()
    {
        _mockRepository = new Mock<ISimpleMatchRepository>();
        _viewModel = new AnalyticsViewModel(_mockRepository.Object);
    }

    // ── helpers ────────────────────────────────────────────────────────────

    private void SetupRepository(MatchStatisticsModel stats, List<MatchModel>? matches = null)
    {
        _mockRepository.Setup(x => x.GetStatisticsAsync(It.IsAny<bool>())).ReturnsAsync(stats);
        _mockRepository.Setup(x => x.GetMatchesAsync(It.IsAny<bool>()))
                       .ReturnsAsync(matches ?? new List<MatchModel>());
    }

    // ── existing tests (preserved) ─────────────────────────────────────────

    [Fact]
    public async Task LoadAsync_ShouldLoadStatistics()
    {
        var stats = new MatchStatisticsModel
        {
            TotalMatches = 10, TotalWins = 6, TotalLosses = 4,
            WinRate = 60.0, AverageDurationSeconds = 300
        };
        SetupRepository(stats);

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.NotNull(_viewModel.Statistics);
        Assert.Equal(10, _viewModel.Statistics.TotalMatches);
        Assert.Equal(60.0, _viewModel.Statistics.WinRate);
        Assert.False(_viewModel.IsRefreshing);
    }

    [Fact]
    public async Task LoadAsync_WhenHasData_ShouldSetHasDataTrue()
    {
        SetupRepository(
            new MatchStatisticsModel { TotalMatches = 5 },
            new List<MatchModel> { new() { Id = 1, Result = "Win" } });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(_viewModel.HasData);
    }

    [Fact]
    public async Task LoadAsync_WhenNoData_ShouldSetHasDataFalse()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 0 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(_viewModel.HasData);
    }

    [Fact]
    public async Task RefreshAsync_ShouldForceRefreshStatistics()
    {
        var stats = new MatchStatisticsModel { TotalMatches = 15, WinRate = 53.3 };
        _mockRepository.Setup(x => x.GetStatisticsAsync(true)).ReturnsAsync(stats);
        _mockRepository.Setup(x => x.GetMatchesAsync(true)).ReturnsAsync(new List<MatchModel>());

        await _viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(15, _viewModel.Statistics.TotalMatches);
        _mockRepository.Verify(x => x.GetStatisticsAsync(true), Times.Once);
        _mockRepository.Verify(x => x.GetMatchesAsync(true), Times.Once);
    }

    [Fact]
    public async Task LoadAsync_WhenExceptionOccurs_ShouldSetHasDataFalse()
    {
        _mockRepository.Setup(x => x.GetStatisticsAsync(false))
                       .ThrowsAsync(new Exception("Test error"));

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(_viewModel.HasData);
        Assert.False(_viewModel.IsRefreshing);
    }

    // ── Requirement 1: statistics mapping tests ────────────────────────────

    [Fact]
    public async Task Statistics_WinRateDecimal_ShouldBeWinRateDividedBy100()
    {
        // 60 % win rate → 0.60 decimal for ProgressBar
        SetupRepository(new MatchStatisticsModel { TotalMatches = 10, WinRate = 60.0 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(0.60, _viewModel.Statistics.WinRateDecimal, precision: 10);
    }

    [Fact]
    public async Task Statistics_WinRateDecimal_WhenZeroWinRate_ShouldBeZero()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 5, WinRate = 0.0 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(0.0, _viewModel.Statistics.WinRateDecimal, precision: 10);
    }

    [Fact]
    public async Task Statistics_WinRateDecimal_WhenFullWinRate_ShouldBeOne()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 5, TotalWins = 5, WinRate = 100.0 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(1.0, _viewModel.Statistics.WinRateDecimal, precision: 10);
    }

    [Fact]
    public async Task Statistics_TotalWins_ShouldMapDirectlyFromRepository()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 7, TotalWins = 5, TotalLosses = 2 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(5, _viewModel.Statistics.TotalWins);
    }

    [Fact]
    public async Task Statistics_TotalLosses_ShouldMapDirectlyFromRepository()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 7, TotalWins = 5, TotalLosses = 2 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, _viewModel.Statistics.TotalLosses);
    }

    [Fact]
    public async Task Statistics_OngoingMatches_ShouldMapDirectlyFromRepository()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 4, OngoingMatches = 1 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(1, _viewModel.Statistics.OngoingMatches);
    }

    [Fact]
    public async Task Statistics_AverageDurationSeconds_ShouldMapDirectlyFromRepository()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 3, AverageDurationSeconds = 425.0 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(425.0, _viewModel.Statistics.AverageDurationSeconds, precision: 5);
    }

    [Fact]
    public async Task Statistics_AverageFinalWorkers_ShouldMapDirectlyFromRepository()
    {
        // "Average Workers Built" label on Analytics page
        SetupRepository(new MatchStatisticsModel { TotalMatches = 3, AverageFinalWorkers = 38.5 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(38.5, _viewModel.Statistics.AverageFinalWorkers, precision: 5);
    }

    [Fact]
    public async Task Statistics_AverageFinalMilitary_ShouldMapDirectlyFromRepository()
    {
        // "Average Military Built" label on Analytics page
        SetupRepository(new MatchStatisticsModel { TotalMatches = 3, AverageFinalMilitary = 22.3 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(22.3, _viewModel.Statistics.AverageFinalMilitary, precision: 5);
    }

    [Fact]
    public async Task Statistics_TotalMilitaryCreated_ShouldMapDirectlyFromRepository()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 3, TotalMilitaryCreated = 180 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(180, _viewModel.Statistics.TotalMilitaryCreated);
    }

    [Fact]
    public async Task Statistics_WithRealisticMatchData_AllDisplayValuesShouldBeConsistent()
    {
        // 20 matches, 12 wins, 8 losses → 60 % win rate
        var stats = new MatchStatisticsModel
        {
            TotalMatches          = 20,
            TotalWins             = 12,
            TotalLosses           = 8,
            OngoingMatches        = 0,
            WinRate               = 60.0,
            AverageDurationSeconds = 420.0,
            AverageFinalWorkers   = 45.5,
            AverageFinalMilitary  = 30.2,
            TotalMilitaryCreated  = 604,
            ExpansionRate         = 40.0,
            AverageUpgrades       = 1.8
        };
        SetupRepository(stats);

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(20, _viewModel.Statistics.TotalMatches);
        Assert.Equal(12, _viewModel.Statistics.TotalWins);
        Assert.Equal(8,  _viewModel.Statistics.TotalLosses);
        Assert.Equal(60.0, _viewModel.Statistics.WinRate);
        Assert.Equal(0.60, _viewModel.Statistics.WinRateDecimal, precision: 10);  // ProgressBar value
        Assert.Equal(420.0, _viewModel.Statistics.AverageDurationSeconds, precision: 5);
        Assert.Equal(45.5,  _viewModel.Statistics.AverageFinalWorkers,    precision: 5);
        Assert.Equal(30.2,  _viewModel.Statistics.AverageFinalMilitary,   precision: 5);
        Assert.Equal(604,   _viewModel.Statistics.TotalMilitaryCreated);
        Assert.False(_viewModel.IsRefreshing);
    }

    [Fact]
    public async Task Statistics_IsRefreshing_ShouldBeFalseAfterLoad()
    {
        SetupRepository(new MatchStatisticsModel { TotalMatches = 1 });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(_viewModel.IsRefreshing);
    }
}
