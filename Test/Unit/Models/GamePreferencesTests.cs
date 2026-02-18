using Web.Services;

namespace Test;

public class GamePreferencesTests
{
    [Fact]
    public void GamePreferences_DefaultValues_AreSet()
    {
        // Arrange & Act
        var preferences = new GamePreferences();

        // Assert
        Assert.Equal("maps/(2)Boxer.scm", preferences.Map);
        Assert.Equal("Protoss", preferences.PlayerRace);
        Assert.False(preferences.AllowUserControl);
        Assert.Equal(0, preferences.HumanPlayerSlots);
        Assert.Equal(1, preferences.ComputerPlayerSlots);
        Assert.Equal("SINGLE_PLAYER", preferences.AutoMenu);
    }

    [Fact]
    public void GamePreferences_CanBeCreatedWithCustomValues()
    {
        // Arrange & Act
        var preferences = new GamePreferences(
            Map: "maps/custom.scm",
            PlayerRace: "Terran",
            AllowUserControl: true,
            HumanPlayerSlots: 2,
            ComputerPlayerSlots: 2,
            ComputerRaces: ["Zerg", "Protoss"],
            PlayerSlots: ["Human", "Computer"],
            AutoMenu: "MULTI_PLAYER"
        );

        // Assert
        Assert.Equal("maps/custom.scm", preferences.Map);
        Assert.Equal("Terran", preferences.PlayerRace);
        Assert.True(preferences.AllowUserControl);
        Assert.Equal(2, preferences.HumanPlayerSlots);
        Assert.Equal(2, preferences.ComputerPlayerSlots);
        Assert.Equal(2, preferences.ComputerRaces.Length);
        Assert.Equal("MULTI_PLAYER", preferences.AutoMenu);
    }

    [Theory]
    [InlineData("Protoss")]
    [InlineData("Terran")]
    [InlineData("Zerg")]
    [InlineData("Random")]
    public void GamePreferences_SupportsAllRaces(string race)
    {
        // Arrange & Act
        var preferences = new GamePreferences(PlayerRace: race);

        // Assert
        Assert.Equal(race, preferences.PlayerRace);
    }

    [Fact]
    public void GamePreferences_IsRecord_SupportsValueEquality()
    {
        // Arrange
        var preferences1 = new GamePreferences(
            Map: "maps/test.scm",
            PlayerRace: "Terran"
        );
        var preferences2 = new GamePreferences(
            Map: "maps/test.scm",
            PlayerRace: "Terran"
        );

        // Act & Assert
        Assert.Equal(preferences1, preferences2);
    }

    [Fact]
    public void GamePreferences_With_CreatesModifiedCopy()
    {
        // Arrange
        var original = new GamePreferences(PlayerRace: "Protoss");

        // Act
        var modified = original with { PlayerRace = "Terran" };

        // Assert
        Assert.Equal("Protoss", original.PlayerRace);
        Assert.Equal("Terran", modified.PlayerRace);
    }

    [Fact]
    public void GamePreferences_SupportsMultipleComputerPlayers()
    {
        // Arrange & Act
        var preferences = new GamePreferences(
            ComputerPlayerSlots: 3,
            ComputerRaces: ["Terran", "Protoss", "Zerg"]
        );

        // Assert
        Assert.Equal(3, preferences.ComputerPlayerSlots);
        Assert.Equal(3, preferences.ComputerRaces.Length);
    }

    [Fact]
    public void GamePreferences_AllowsHumanPlayerSlots()
    {
        // Arrange & Act
        var preferences = new GamePreferences(HumanPlayerSlots: 4);

        // Assert
        Assert.Equal(4, preferences.HumanPlayerSlots);
    }

    [Theory]
    [InlineData("SINGLE_PLAYER")]
    [InlineData("MULTI_PLAYER")]
    [InlineData("LAN")]
    public void GamePreferences_SupportsAutoMenuOptions(string autoMenu)
    {
        // Arrange & Act
        var preferences = new GamePreferences(AutoMenu: autoMenu);

        // Assert
        Assert.Equal(autoMenu, preferences.AutoMenu);
    }

    [Fact]
    public void GamePreferences_MapPathCanBeCustom()
    {
        // Arrange & Act
        var preferences = new GamePreferences(Map: "maps/(4)Python.scx");

        // Assert
        Assert.Equal("maps/(4)Python.scx", preferences.Map);
    }
}
