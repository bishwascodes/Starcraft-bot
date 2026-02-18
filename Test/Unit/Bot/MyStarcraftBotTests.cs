using Shared;

namespace Test;

public class MyStarcraftBotTests
{
    [Fact]
    public void MyStarcraftBot_InitialState_IsCorrect()
    {
        // Arrange & Act
        var bot = new MyStarcraftBot();

        // Assert
        Assert.False(bot.IsRunning);
        Assert.False(bot.InGame);
        Assert.Equal(0, bot.WorkerCount);
        Assert.Equal(0, bot.MilitaryCount);
        Assert.Equal(0, bot.Minerals);
        Assert.Equal(0, bot.Gas);
        Assert.Equal(0, bot.SupplyUsed);
        Assert.Equal(0, bot.SupplyTotal);
        Assert.Equal("Idle", bot.BotMode);
        Assert.Null(bot.CommandReceived);
    }

    [Fact]
    public void Connect_SetsIsRunningToTrue()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var statusChangedFired = false;
        bot.StatusChanged += () => statusChangedFired = true;

        // Act
        bot.Connect();
        Thread.Sleep(100);

        // Assert
        Assert.True(bot.IsRunning);
        Assert.True(statusChangedFired);

        // Cleanup
        bot.Disconnect();
    }

    [Fact]
    public void Disconnect_SetsIsRunningAndInGameToFalse()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        bot.Connect();
        Thread.Sleep(100);
        var statusChangedFired = false;
        bot.StatusChanged += () => statusChangedFired = true;

        // Act
        bot.Disconnect();

        // Assert
        Assert.False(bot.IsRunning);
        Assert.False(bot.InGame);
        Assert.True(statusChangedFired);
    }

    [Fact]
    public void OnStart_SetsInGameToTrue()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var statusChangedFired = false;
        bot.StatusChanged += () => statusChangedFired = true;

        // Act
        bot.OnStart();

        // Assert
        Assert.True(bot.InGame);
        Assert.Equal("Starting", bot.BotMode);
        Assert.True(statusChangedFired);
    }

    [Fact]
    public void OnEnd_ResetsAllCountersToZero()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        bot.OnStart();

        // Act
        bot.OnEnd(isWinner: true);

        // Assert
        Assert.False(bot.InGame);
        Assert.Equal("Idle", bot.BotMode);
        Assert.Equal(0, bot.WorkerCount);
        Assert.Equal(0, bot.MilitaryCount);
        Assert.Equal(0, bot.Minerals);
        Assert.Equal(0, bot.Gas);
        Assert.Equal(0, bot.SupplyUsed);
        Assert.Equal(0, bot.SupplyTotal);
    }

    [Fact]
    public void OnEnd_FiresStatusChangedEvent()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var statusChangedFired = false;
        bot.StatusChanged += () => statusChangedFired = true;

        // Act
        bot.OnEnd(isWinner: false);

        // Assert
        Assert.True(statusChangedFired);
    }

    [Fact]
    public void CommandReceived_CanBeSetAndCleared()
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act
        bot.CommandReceived = "attack";

        // Assert
        Assert.Equal("attack", bot.CommandReceived);

        // Act
        bot.CommandReceived = null;

        // Assert
        Assert.Null(bot.CommandReceived);
    }

    [Theory]
    [InlineData("attack")]
    [InlineData("defend")]
    [InlineData("expand")]
    public void CommandReceived_AcceptsValidCommands(string command)
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act
        bot.CommandReceived = command;

        // Assert
        Assert.Equal(command, bot.CommandReceived);
    }

    [Fact]
    public void GameSpeedToSet_CanBeModified()
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act
        bot.GameSpeedToSet = 20;

        // Assert
        Assert.Equal(20, bot.GameSpeedToSet);
    }

    [Fact]
    public void GameSpeedToSet_DefaultsToNull()
    {
        // Arrange & Act
        var bot = new MyStarcraftBot();

        // Assert
        Assert.Null(bot.GameSpeedToSet);
    }

    [Fact]
    public void StatusChanged_EventCanBeSubscribed()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var eventFiredCount = 0;
        bot.StatusChanged += () => eventFiredCount++;

        // Act
        bot.Connect();
        Thread.Sleep(100);
        bot.Disconnect();

        // Assert
        Assert.True(eventFiredCount >= 2);
    }

    [Fact]
    public void StatusChanged_EventCanHaveMultipleSubscribers()
    {
        // Arrange
        var bot = new MyStarcraftBot();
        var subscriber1Fired = false;
        var subscriber2Fired = false;
        bot.StatusChanged += () => subscriber1Fired = true;
        bot.StatusChanged += () => subscriber2Fired = true;

        // Act
        bot.OnStart();

        // Assert
        Assert.True(subscriber1Fired);
        Assert.True(subscriber2Fired);
    }

    [Fact]
    public void OnFrame_DoesNotThrow_WhenGameIsNull()
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act & Assert - Should not throw
        bot.OnFrame();
    }

    [Fact]
    public void Game_DefaultsToNull()
    {
        // Arrange & Act
        var bot = new MyStarcraftBot();

        // Assert
        Assert.Null(bot.Game);
    }

    [Fact]
    public void ScoutingSystem_InitialState_ScoutNotSent()
    {
        // Arrange & Act
        var bot = new MyStarcraftBot();

        // Assert
        Assert.False(bot.ScoutSent);
        Assert.False(bot.EnemyLocationDiscovered);
        Assert.Null(bot.EnemyBaseLocation);
    }

    [Fact]
    public void ScoutingSystem_AfterOnStart_ResetsScoutingState()
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act
        bot.OnStart();

        // Assert
        Assert.False(bot.ScoutSent);
        Assert.False(bot.EnemyLocationDiscovered);
    }


    [Fact]
    public void StrategySystem_DefaultStrategy_IsBalanced()
    {
        // Arrange & Act
        var bot = new MyStarcraftBot();

        // Assert
        Assert.Equal(BotStrategy.Balanced, bot.CurrentStrategy);
    }

    [Theory]
    [InlineData(BotStrategy.Aggressive)]
    [InlineData(BotStrategy.Economic)]
    [InlineData(BotStrategy.Defensive)]
    [InlineData(BotStrategy.Balanced)]
    public void StrategySystem_CanSetStrategy(BotStrategy strategy)
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act
        bot.CurrentStrategy = strategy;

        // Assert
        Assert.Equal(strategy, bot.CurrentStrategy);
    }

    [Fact]
    public void SupplyManagement_InitialState_NotSupplyBlocked()
    {
        // Arrange & Act
        var bot = new MyStarcraftBot();

        // Assert
        Assert.Equal(0, bot.SupplyBlockedFrames);
    }

    [Fact]
    public void SupplyManagement_AfterOnStart_ResetsSupplyBlockedFrames()
    {
        // Arrange
        var bot = new MyStarcraftBot();

        // Act
        bot.OnStart();

        // Assert
        Assert.Equal(0, bot.SupplyBlockedFrames);
    }

}
