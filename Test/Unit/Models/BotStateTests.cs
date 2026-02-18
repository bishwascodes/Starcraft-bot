using Shared;

namespace Test;

public class BotStateTests
{
    [Fact]
    public void BotState_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var state = new BotState();

        // Assert
        Assert.False(state.IsRunning);
        Assert.False(state.InGame);
        Assert.Equal(0, state.WorkerCount);
        Assert.Equal(0, state.MilitaryCount);
        Assert.Equal(0, state.Minerals);
        Assert.Equal(0, state.Gas);
        Assert.Equal(0, state.SupplyUsed);
        Assert.Equal(0, state.SupplyTotal);
        Assert.Equal("Idle", state.BotMode);
    }

    [Fact]
    public void BotState_AllProperties_CanBeSet()
    {
        // Arrange & Act
        var state = new BotState
        {
            IsRunning = true,
            InGame = true,
            WorkerCount = 15,
            MilitaryCount = 10,
            Minerals = 500,
            Gas = 200,
            SupplyUsed = 50,
            SupplyTotal = 100,
            BotMode = "Attacking"
        };

        // Assert
        Assert.True(state.IsRunning);
        Assert.True(state.InGame);
        Assert.Equal(15, state.WorkerCount);
        Assert.Equal(10, state.MilitaryCount);
        Assert.Equal(500, state.Minerals);
        Assert.Equal(200, state.Gas);
        Assert.Equal(50, state.SupplyUsed);
        Assert.Equal(100, state.SupplyTotal);
        Assert.Equal("Attacking", state.BotMode);
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(10, 5, 100, 50)]
    [InlineData(50, 30, 1000, 500)]
    public void BotState_SupportsVariousResourceCounts(int workers, int military, int minerals, int gas)
    {
        // Arrange & Act
        var state = new BotState
        {
            WorkerCount = workers,
            MilitaryCount = military,
            Minerals = minerals,
            Gas = gas
        };

        // Assert
        Assert.Equal(workers, state.WorkerCount);
        Assert.Equal(military, state.MilitaryCount);
        Assert.Equal(minerals, state.Minerals);
        Assert.Equal(gas, state.Gas);
    }

    [Theory]
    [InlineData("Idle")]
    [InlineData("Starting")]
    [InlineData("Building Workers")]
    [InlineData("Building Army")]
    [InlineData("Attacking")]
    [InlineData("Defending")]
    [InlineData("Expanding")]
    [InlineData("Ready to Attack")]
    public void BotState_SupportsDifferentModes(string mode)
    {
        // Arrange & Act
        var state = new BotState { BotMode = mode };

        // Assert
        Assert.Equal(mode, state.BotMode);
    }

    [Fact]
    public void BotState_SupplyValues_CanBeEqual()
    {
        // Arrange & Act
        var state = new BotState
        {
            SupplyUsed = 100,
            SupplyTotal = 100
        };

        // Assert
        Assert.Equal(state.SupplyUsed, state.SupplyTotal);
    }

    [Fact]
    public void BotState_CanRepresentSupplyBlocked()
    {
        // Arrange & Act
        var state = new BotState
        {
            SupplyUsed = 50,
            SupplyTotal = 50
        };

        // Assert
        Assert.True(state.SupplyUsed >= state.SupplyTotal);
    }

    [Fact]
    public void BotState_ResourcesCanBeZero()
    {
        // Arrange & Act
        var state = new BotState
        {
            Minerals = 0,
            Gas = 0
        };

        // Assert
        Assert.Equal(0, state.Minerals);
        Assert.Equal(0, state.Gas);
    }
}
