using Moq;
using Xunit;

namespace Test;

/// <summary>
/// Unit tests for match filter state → repository query-parameter mapping.
/// Tests verify that every combination of filter selections is translated
/// into the correct arguments passed to ISimpleMatchRepository.GetMatchesAsync.
/// </summary>
public class MatchFilteringTests
{
    private readonly Mock<ISimpleMatchRepository> _mockRepository;
    private readonly FilteredHistoryViewModel _viewModel;

    public MatchFilteringTests()
    {
        _mockRepository = new Mock<ISimpleMatchRepository>();
        // Default setup: accept any filter call and return empty list
        _mockRepository
            .Setup(x => x.GetMatchesAsync(
                It.IsAny<bool>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<int>()))
            .ReturnsAsync(new List<MatchModel>());
        _mockRepository.Setup(x => x.IsOnline).Returns(true);

        _viewModel = new FilteredHistoryViewModel(_mockRepository.Object);
    }

    // ── result filter ──────────────────────────────────────────────────────

    [Fact]
    public async Task WhenResultFilterIsAll_RepositoryReceivesNullForResult()
    {
        _viewModel.SelectedResult = "All";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false,
            null,   // strategy – "All" → null
            null,   // result  – "All" → null
            null,   // from    – sentinel → null
            null,   // to      – sentinel → null
            50
        ), Times.Once);
    }

    [Fact]
    public async Task WhenResultFilterIsWin_RepositoryReceivesWinForResult()
    {
        _viewModel.SelectedResult = "Win";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false,
            null,   // strategy – "All" → null
            "Win",  // result  – exact value
            null,
            null,
            50
        ), Times.Once);
    }

    [Fact]
    public async Task WhenResultFilterIsLoss_RepositoryReceivesLossForResult()
    {
        _viewModel.SelectedResult = "Loss";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false, null, "Loss", null, null, 50), Times.Once);
    }

    [Fact]
    public async Task WhenResultFilterIsOngoing_RepositoryReceivesOngoingForResult()
    {
        _viewModel.SelectedResult = "Ongoing";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false, null, "Ongoing", null, null, 50), Times.Once);
    }

    // ── strategy filter ────────────────────────────────────────────────────

    [Fact]
    public async Task WhenStrategyFilterIsAll_RepositoryReceivesNullForStrategy()
    {
        _viewModel.SelectedStrategy = "All";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false,
            null,   // strategy – "All" → null
            null,
            null,
            null,
            50
        ), Times.Once);
    }

    [Fact]
    public async Task WhenStrategyFilterIsAggressive_RepositoryReceivesAggressiveForStrategy()
    {
        _viewModel.SelectedStrategy = "Aggressive";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false, "Aggressive", null, null, null, 50), Times.Once);
    }

    [Fact]
    public async Task WhenStrategyFilterIsBalanced_RepositoryReceivesBalancedForStrategy()
    {
        _viewModel.SelectedStrategy = "Balanced";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false, "Balanced", null, null, null, 50), Times.Once);
    }

    // ── combined filters ───────────────────────────────────────────────────

    [Fact]
    public async Task WhenBothFiltersSet_RepositoryReceivesBothValues()
    {
        _viewModel.SelectedStrategy = "Economic";
        _viewModel.SelectedResult   = "Win";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false, "Economic", "Win", null, null, 50), Times.Once);
    }

    // ── date filters ───────────────────────────────────────────────────────

    [Fact]
    public async Task WhenDatesAreAtSentinelValues_RepositoryReceivesNullDates()
    {
        // FromDate and ToDate are set to sentinel values in constructor – should map to null
        // (so users see unfiltered results by default)
        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false,
            null,   // strategy
            null,   // result
            null,   // from  – sentinel → null
            null,   // to    – sentinel → null
            50
        ), Times.Once);
    }

    [Fact]
    public async Task WhenFromDateIsCustom_RepositoryReceivesThatDate()
    {
        var customFrom = new DateTime(2024, 1, 15);
        _viewModel.FromDate = customFrom;

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false,
            null,
            null,
            It.Is<DateTime?>(d => d.HasValue && d.Value.Date == customFrom.Date),
            null,
            50
        ), Times.Once);
    }

    [Fact]
    public async Task WhenToDateIsCustom_RepositoryReceivesThatDate()
    {
        var customTo = new DateTime(2025, 6, 1);
        _viewModel.ToDate = customTo;

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false,
            null,
            null,
            null,
            It.Is<DateTime?>(d => d.HasValue && d.Value.Date == customTo.Date),
            50
        ), Times.Once);
    }

    [Fact]
    public async Task WhenAllFiltersSet_RepositoryReceivesAllValues()
    {
        var from = new DateTime(2024, 3, 1);
        var to   = new DateTime(2025, 3, 1);

        _viewModel.SelectedStrategy = "Defensive";
        _viewModel.SelectedResult   = "Loss";
        _viewModel.FromDate         = from;
        _viewModel.ToDate           = to;

        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            false,
            "Defensive",
            "Loss",
            It.Is<DateTime?>(d => d.HasValue && d.Value.Date == from.Date),
            It.Is<DateTime?>(d => d.HasValue && d.Value.Date == to.Date),
            50
        ), Times.Once);
    }

    // ── limit ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task LoadCommand_AlwaysPasses50AsTheLimit()
    {
        await _viewModel.LoadCommand.ExecuteAsync(null);

        _mockRepository.Verify(x => x.GetMatchesAsync(
            It.IsAny<bool>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<DateTime?>(),
            It.IsAny<DateTime?>(),
            50   // limit must always be 50
        ), Times.Once);
    }

    // ── result state ───────────────────────────────────────────────────────

    [Fact]
    public async Task WhenRepositoryReturnsMatches_ViewModelMatchCountIsCorrect()
    {
        var returnedMatches = new List<MatchModel>
        {
            new() { Id = 1, Result = "Win",  Strategy = "Aggressive" },
            new() { Id = 2, Result = "Win",  Strategy = "Aggressive" },
            new() { Id = 3, Result = "Loss", Strategy = "Balanced"   }
        };
        _mockRepository
            .Setup(x => x.GetMatchesAsync(false, "Aggressive", null, null, null, 50))
            .ReturnsAsync(returnedMatches);

        _viewModel.SelectedStrategy = "Aggressive";
        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(3, _viewModel.Matches.Count);
        Assert.False(_viewModel.HasNoMatches);
    }

    [Fact]
    public async Task WhenRepositoryReturnsEmpty_HasNoMatchesIsTrue()
    {
        _viewModel.SelectedResult = "Win";
        // Default setup already returns empty list for any filter call

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(_viewModel.HasNoMatches);
        Assert.Empty(_viewModel.Matches);
    }

    [Fact]
    public async Task IsRefreshing_ShouldBeFalseAfterLoad()
    {
        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(_viewModel.IsRefreshing);
    }
}
