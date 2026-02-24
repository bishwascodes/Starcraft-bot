using Shared;

namespace Test;

public class BotCommandTests
{
    [Fact]
    public void BotCommand_DefaultCommand_IsEmptyString()
    {
        // Arrange & Act
        var command = new BotCommand();

        // Assert
        Assert.Equal(string.Empty, command.Command);
    }

    [Theory]
    [InlineData("attack")]
    [InlineData("defend")]
    [InlineData("expand")]
    public void BotCommand_CanSetValidCommands(string commandText)
    {
        // Arrange & Act
        var command = new BotCommand { Command = commandText };

        // Assert
        Assert.Equal(commandText, command.Command);
    }

    [Theory]
    [InlineData("ATTACK", "attack")]
    [InlineData("Defend", "defend")]
    [InlineData("ExPaNd", "expand")]
    public void BotCommand_CommandComparison_IsCaseInsensitive(string input, string expected)
    {
        // Arrange
        var command = new BotCommand { Command = input };

        // Act
        var isEqual = command.Command.Equals(expected, StringComparison.OrdinalIgnoreCase);

        // Assert
        Assert.True(isEqual);
    }

    [Fact]
    public void BotCommand_CanBeInitializedWithValue()
    {
        // Arrange & Act
        var command = new BotCommand { Command = "attack" };

        // Assert
        Assert.NotNull(command.Command);
        Assert.Equal("attack", command.Command);
    }

    [Fact]
    public void BotCommand_SupportsEmptyCommand()
    {
        // Arrange & Act
        var command = new BotCommand { Command = "" };

        // Assert
        Assert.NotNull(command.Command);
        Assert.Empty(command.Command);
    }

    [Fact]
    public void BotCommand_CommandProperty_IsNotNull()
    {
        // Arrange & Act
        var command = new BotCommand();

        // Assert
        Assert.NotNull(command.Command);
    }

    [Theory]
    [InlineData("attack", "attack")]
    [InlineData("defend", "defend")]
    [InlineData("expand", "expand")]
    public void BotCommand_PreservesExactValue(string input, string expected)
    {
        // Arrange & Act
        var command = new BotCommand { Command = input };

        // Assert
        Assert.Equal(expected, command.Command);
    }

    [Fact]
    public void BotCommand_CanContainWhitespace()
    {
        // Arrange & Act
        var command = new BotCommand { Command = "  attack  " };

        // Assert
        Assert.Equal("  attack  ", command.Command);
    }
}
