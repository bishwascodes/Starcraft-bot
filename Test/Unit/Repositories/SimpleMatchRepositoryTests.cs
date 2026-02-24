using Moq;
using Xunit;

namespace Test;

/// <summary>
/// Unit tests for SimpleMatchRepository (1 point)
/// Tests offline/online behavior, caching, and error handling
/// </summary>
public class SimpleMatchRepositoryTests
{
    private readonly Mock<IMatchApiService> _mockApiService;
    private readonly Mock<IMatchCacheService> _mockCacheService;
    private readonly Mock<IConnectivity> _mockConnectivity;
    private readonly SimpleMatchRepository _repository;

    public SimpleMatchRepositoryTests()
    {
        _mockApiService = new Mock<IMatchApiService>();
        _mockCacheService = new Mock<IMatchCacheService>();
        _mockConnectivity = new Mock<IConnectivity>();

        _repository = new SimpleMatchRepository(
            _mockApiService.Object,
            _mockCacheService.Object,
            _mockConnectivity.Object);
    }

    [Fact]
    public async Task GetMatchesAsync_WhenOffline_ShouldReturnCachedData()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.None);
        var cachedMatches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Terran", Result = "Win" },
            new MatchModel { Id = 2, Race = "Protoss", Result = "Loss" }
        };
        _mockCacheService.Setup(x => x.GetCachedMatchesAsync())
            .ReturnsAsync(cachedMatches);

        // Act
        var result = await _repository.GetMatchesAsync(forceRefresh: false);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(cachedMatches, result);
        _mockApiService.Verify(x => x.GetAllMatchesAsync(), Times.Never);
        _mockCacheService.Verify(x => x.GetCachedMatchesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetMatchesAsync_WhenOnlineAndForceRefresh_ShouldFetchFromApi()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.Internet);
        var apiMatches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Zerg", Result = "Win" }
        };
        _mockApiService.Setup(x => x.GetAllMatchesAsync()).ReturnsAsync(apiMatches);
        _mockCacheService.Setup(x => x.SaveMatchesCacheAsync(It.IsAny<List<MatchModel>>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _repository.GetMatchesAsync(forceRefresh: true);

        // Assert
        Assert.Single(result);
        Assert.Equal(apiMatches, result);
        _mockApiService.Verify(x => x.GetAllMatchesAsync(), Times.Once);
        _mockCacheService.Verify(x => x.SaveMatchesCacheAsync(apiMatches), Times.Once);
    }

    [Fact]
    public async Task GetMatchesAsync_WhenApiFailsAndOnline_ShouldFallbackToCache()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.Internet);
        _mockApiService.Setup(x => x.GetAllMatchesAsync())
            .ThrowsAsync(new HttpRequestException("Network error"));
        var cachedMatches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Terran", Result = "Win" }
        };
        _mockCacheService.Setup(x => x.GetCachedMatchesAsync())
            .ReturnsAsync(cachedMatches);

        // Act
        var result = await _repository.GetMatchesAsync(forceRefresh: true);

        // Assert
        Assert.Single(result);
        Assert.Equal(cachedMatches, result);
        _mockApiService.Verify(x => x.GetAllMatchesAsync(), Times.Once);
        _mockCacheService.Verify(x => x.GetCachedMatchesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetMatchesAsync_WhenOnlineAndNoForceRefresh_ShouldTryApiFirst()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.Internet);
        var apiMatches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Race = "Protoss", Result = "Win" }
        };
        _mockApiService.Setup(x => x.GetAllMatchesAsync()).ReturnsAsync(apiMatches);

        // Act
        var result = await _repository.GetMatchesAsync(forceRefresh: false);

        // Assert
        Assert.Single(result);
        Assert.Equal(apiMatches, result);
        _mockApiService.Verify(x => x.GetAllMatchesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetStatisticsAsync_WhenOffline_ShouldReturnCachedStatistics()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.None);
        var cachedStats = new MatchStatisticsModel
        {
            TotalMatches = 10,
            WinRate = 60.0,
            TotalWins = 6,
            TotalLosses = 4
        };
        _mockCacheService.Setup(x => x.GetCachedStatisticsAsync())
            .ReturnsAsync(cachedStats);

        // Act
        var result = await _repository.GetStatisticsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(10, result.TotalMatches);
        Assert.Equal(60.0, result.WinRate);
        _mockApiService.Verify(x => x.GetStatisticsAsync(), Times.Never);
    }

    [Fact]
    public async Task GetStatisticsAsync_WhenOnline_ShouldFetchFromApi()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.Internet);
        var apiStats = new MatchStatisticsModel
        {
            TotalMatches = 15,
            WinRate = 53.3,
            TotalWins = 8,
            TotalLosses = 7
        };
        _mockApiService.Setup(x => x.GetStatisticsAsync()).ReturnsAsync(apiStats);

        // Act
        var result = await _repository.GetStatisticsAsync(forceRefresh: true);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(15, result.TotalMatches);
        Assert.Equal(53.3, result.WinRate);
        _mockApiService.Verify(x => x.GetStatisticsAsync(), Times.Once);
    }

    [Fact]
    public void IsOnline_WhenInternetAvailable_ShouldReturnTrue()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.Internet);

        // Act
        var isOnline = _repository.IsOnline;

        // Assert
        Assert.True(isOnline);
    }

    [Fact]
    public void IsOnline_WhenNoInternet_ShouldReturnFalse()
    {
        // Arrange
        _mockConnectivity.Setup(x => x.NetworkAccess).Returns(NetworkAccess.None);

        // Act
        var isOnline = _repository.IsOnline;

        // Assert
        Assert.False(isOnline);
    }
}
