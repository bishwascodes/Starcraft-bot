using Web.Services;
using Shared;

namespace Test;

public class StarCraftServiceTests
{
    [Fact]
    public void GetMapOptions_ReturnsListOfStrings()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var service = new StarCraftService(bot);

        // Act
        var result = service.GetMapOptions();

        // Assert
        Assert.NotNull(result);
        Assert.IsType<List<string>>(result);
    }

    [Fact]
    public void GetMapOptions_ReturnsMapPathsStartingWithMaps()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var service = new StarCraftService(bot);

        // Act
        var result = service.GetMapOptions();

        // Assert
        Assert.NotNull(result);
        if (result.Count > 0)
        {
            Assert.All(result, map => Assert.StartsWith("maps/", map));
        }
    }

    [Fact]
    public void Constructor_InitializesWithBot()
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act
        var service = new StarCraftService(bot);

        // Assert
        Assert.NotNull(service);
    }

    [Fact]
    public void GetMapOptions_ReturnsSortedList()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var service = new StarCraftService(bot);

        // Act
        var result = service.GetMapOptions();

        // Assert
        Assert.NotNull(result);
        if (result.Count > 1)
        {
            var sorted = result.OrderBy(x => x).ToList();
            Assert.Equal(sorted, result);
        }
    }
}
