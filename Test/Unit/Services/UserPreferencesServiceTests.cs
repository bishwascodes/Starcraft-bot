using Web.Services;
using System.Text.Json;

namespace Test;

public class UserPreferencesServiceTests
{
    private readonly string _testPreferencesPath;
    private readonly UserPreferencesService _service;

    public UserPreferencesServiceTests()
    {
        _service = new UserPreferencesService();
        _testPreferencesPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "userGamePreference.json"
        );
    }

    [Fact]
    public void LoadPreferences_ReturnsNull_WhenFileDoesNotExist()
    {
        // Arrange
        if (File.Exists(_testPreferencesPath))
        {
            File.Delete(_testPreferencesPath);
        }

        // Act
        var result = _service.LoadPreferences();

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void SavePreferences_CreatesFile()
    {
        // Arrange
        var preferences = new GamePreferences(
            Map: "maps/test.scm",
            PlayerRace: "Terran",
            AllowUserControl: true,
            HumanPlayerSlots: 1,
            ComputerPlayerSlots: 1,
            ComputerRaces: ["Protoss"],
            PlayerSlots: ["Human"],
            AutoMenu: "SINGLE_PLAYER"
        );

        try
        {
            // Act
            _service.SavePreferences(preferences);

            // Assert
            Assert.True(File.Exists(_testPreferencesPath));
        }
        finally
        {
            // Cleanup
            if (File.Exists(_testPreferencesPath))
            {
                File.Delete(_testPreferencesPath);
            }
        }
    }

    [Fact]
    public void SaveAndLoad_RoundTrip_PreservesData()
    {
        // Arrange
        var originalPreferences = new GamePreferences(
            Map: "maps/test.scm",
            PlayerRace: "Zerg",
            AllowUserControl: false,
            HumanPlayerSlots: 0,
            ComputerPlayerSlots: 2,
            ComputerRaces: ["Terran", "Protoss"],
            PlayerSlots: ["Computer", "Computer"],
            AutoMenu: "SINGLE_PLAYER"
        );

        try
        {
            // Act
            _service.SavePreferences(originalPreferences);
            var loadedPreferences = _service.LoadPreferences();

            // Assert
            Assert.NotNull(loadedPreferences);
            Assert.Equal(originalPreferences.Map, loadedPreferences.Map);
            Assert.Equal(originalPreferences.PlayerRace, loadedPreferences.PlayerRace);
            Assert.Equal(originalPreferences.AllowUserControl, loadedPreferences.AllowUserControl);
            Assert.Equal(originalPreferences.HumanPlayerSlots, loadedPreferences.HumanPlayerSlots);
            Assert.Equal(originalPreferences.ComputerPlayerSlots, loadedPreferences.ComputerPlayerSlots);
        }
        finally
        {
            // Cleanup
            if (File.Exists(_testPreferencesPath))
            {
                File.Delete(_testPreferencesPath);
            }
        }
    }

    [Fact]
    public void SavePreferences_OverwritesExistingFile()
    {
        // Arrange
        var firstPreferences = new GamePreferences(
            Map: "maps/first.scm",
            PlayerRace: "Terran"
        );
        var secondPreferences = new GamePreferences(
            Map: "maps/second.scm",
            PlayerRace: "Protoss"
        );

        try
        {
            // Act
            _service.SavePreferences(firstPreferences);
            _service.SavePreferences(secondPreferences);
            var result = _service.LoadPreferences();

            // Assert
            Assert.NotNull(result);
            Assert.Equal("maps/second.scm", result.Map);
            Assert.Equal("Protoss", result.PlayerRace);
        }
        finally
        {
            // Cleanup
            if (File.Exists(_testPreferencesPath))
            {
                File.Delete(_testPreferencesPath);
            }
        }
    }

    [Fact]
    public void SavePreferences_CreatesValidJson()
    {
        // Arrange
        var preferences = new GamePreferences(
            Map: "maps/test.scm",
            PlayerRace: "Terran"
        );

        try
        {
            // Act
            _service.SavePreferences(preferences);
            var json = File.ReadAllText(_testPreferencesPath);
            var parsed = JsonSerializer.Deserialize<GamePreferences>(json);

            // Assert
            Assert.NotNull(parsed);
            Assert.Equal(preferences.Map, parsed.Map);
            Assert.Equal(preferences.PlayerRace, parsed.PlayerRace);
        }
        finally
        {
            // Cleanup
            if (File.Exists(_testPreferencesPath))
            {
                File.Delete(_testPreferencesPath);
            }
        }
    }
}
