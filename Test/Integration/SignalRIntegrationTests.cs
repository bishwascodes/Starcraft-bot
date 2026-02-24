using Microsoft.AspNetCore.SignalR.Client;
using Web.DTOs;
using Xunit.Abstractions;

namespace Test.Integration;

/// <summary>
/// Integration tests for SignalR GameStateHub
/// Tests real-time connection, subscription, and message broadcasting (2 points)
/// </summary>
public class SignalRIntegrationTests : IClassFixture<TestWebApplicationFactory>, IAsyncLifetime
{
    private readonly TestWebApplicationFactory _factory;
    private readonly ITestOutputHelper _output;
    private HubConnection? _hubConnection;

    public SignalRIntegrationTests(TestWebApplicationFactory factory, ITestOutputHelper output)
    {
        _factory = factory;
        _output = output;
    }

    public async Task InitializeAsync()
    {
        // Create SignalR client connection
        var server = _factory.Server;
        var hubUrl = $"{server.BaseAddress}hubs/gamestate";
        

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
            })
            .Build();

        await _hubConnection.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
        }
    }

    [Fact]
    public async Task SignalRConnection_ShouldConnect_Successfully()
    {
        // Assert
        Assert.NotNull(_hubConnection);
        Assert.Equal(HubConnectionState.Connected, _hubConnection.State);
   
    }

    [Fact]
    public async Task SignalRHub_ShouldReceiveGameStateUpdates()
    {
        // Arrange
        Assert.NotNull(_hubConnection);
        
        var receivedState = new TaskCompletionSource<GameStateDto>();
        
        _hubConnection.On<GameStateDto>("ReceiveGameState", (state) =>
        {
          
            receivedState.TrySetResult(state);
        });

        // Subscribe to updates
        await _hubConnection.InvokeAsync("SubscribeToUpdates");
      

        // Act - Wait for game state broadcast (background service broadcasts every 2-3 seconds)
        // Use a longer timeout to account for the broadcast interval
        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(10));
        var completedTask = await Task.WhenAny(receivedState.Task, timeoutTask);

        // Assert
        Assert.True(completedTask == receivedState.Task, "Should receive game state update within timeout period");
        
        var state = await receivedState.Task;
        Assert.NotNull(state);
        Assert.True(state.WorkerCount >= 0);
        Assert.True(state.MilitaryCount >= 0);
        Assert.True(state.Minerals >= 0);
        Assert.True(state.Gas >= 0);
        
    }

    [Fact]
    public async Task SignalRHub_SubscribeToUpdates_ShouldAddToGroup()
    {
        // Arrange
        Assert.NotNull(_hubConnection);
        
        // Act
        await _hubConnection.InvokeAsync("SubscribeToUpdates");
        
        // Assert - No exception means successful subscription
        Assert.Equal(HubConnectionState.Connected, _hubConnection.State);
        
    }

    [Fact]
    public async Task SignalRHub_UnsubscribeFromUpdates_ShouldRemoveFromGroup()
    {
        // Arrange
        Assert.NotNull(_hubConnection);
        
        // Subscribe first
        await _hubConnection.InvokeAsync("SubscribeToUpdates");
        
        // Act
        await _hubConnection.InvokeAsync("UnsubscribeFromUpdates");
        
        // Assert - No exception means successful unsubscription
        Assert.Equal(HubConnectionState.Connected, _hubConnection.State);
      
    }

    [Fact]
    public async Task SignalRHub_MultipleClients_ShouldBothReceiveUpdates()
    {
        // Arrange
        Assert.NotNull(_hubConnection);
        
        // Create a second client connection
        var server = _factory.Server;
        var hubUrl = $"{server.BaseAddress}hubs/gamestate";
        
        var secondConnection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
            })
            .Build();

        await secondConnection.StartAsync();

        var client1Received = new TaskCompletionSource<GameStateDto>();
        var client2Received = new TaskCompletionSource<GameStateDto>();

        _hubConnection.On<GameStateDto>("ReceiveGameState", state => client1Received.TrySetResult(state));
        secondConnection.On<GameStateDto>("ReceiveGameState", state => client2Received.TrySetResult(state));

        // Act - Both subscribe
        await _hubConnection.InvokeAsync("SubscribeToUpdates");
        await secondConnection.InvokeAsync("SubscribeToUpdates");


        // Wait for both to receive updates
        var timeout = Task.Delay(TimeSpan.FromSeconds(10));
        var bothReceived = Task.WhenAll(client1Received.Task, client2Received.Task);
        var completed = await Task.WhenAny(bothReceived, timeout);

        // Assert
        Assert.True(completed == bothReceived, "Both clients should receive game state updates");
        
        var state1 = await client1Received.Task;
        var state2 = await client2Received.Task;
        
        Assert.NotNull(state1);
        Assert.NotNull(state2);
        
     
        // Cleanup
        await secondConnection.DisposeAsync();
    }

    [Fact]
    public async Task SignalRHub_Reconnection_ShouldWorkAfterDisconnect()
    {
        // Arrange
        Assert.NotNull(_hubConnection);
        
        // Act - Disconnect
        await _hubConnection.StopAsync();
        Assert.Equal(HubConnectionState.Disconnected, _hubConnection.State);
     

        // Reconnect
        await _hubConnection.StartAsync();
        
        // Assert
        Assert.Equal(HubConnectionState.Connected, _hubConnection.State);
    
    }

    [Fact]
    public async Task SignalRHub_GameStateDto_ShouldHaveAllRequiredFields()
    {
        // Arrange
        Assert.NotNull(_hubConnection);
        
        var receivedState = new TaskCompletionSource<GameStateDto>();
        _hubConnection.On<GameStateDto>("ReceiveGameState", state => receivedState.TrySetResult(state));

        await _hubConnection.InvokeAsync("SubscribeToUpdates");

        // Act
        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(10));
        var completedTask = await Task.WhenAny(receivedState.Task, timeoutTask);
        
        Assert.True(completedTask == receivedState.Task, "Should receive game state");
        
        var state = await receivedState.Task;

        // Assert - Verify all fields are present
        Assert.NotNull(state);
        Assert.NotNull(state.StrategyMode);
        Assert.True(state.WorkerCount >= 0, "WorkerCount should be non-negative");
        Assert.True(state.MilitaryCount >= 0, "MilitaryCount should be non-negative");
        Assert.True(state.Minerals >= 0, "Minerals should be non-negative");
        Assert.True(state.Gas >= 0, "Gas should be non-negative");
        Assert.True(state.SupplyUsed >= 0, "SupplyUsed should be non-negative");
        Assert.True(state.SupplyTotal >= 0, "SupplyTotal should be non-negative");
        Assert.True(state.FrameCount >= 0, "FrameCount should be non-negative");
        Assert.True(state.GameTimeSeconds >= 0, "GameTimeSeconds should be non-negative");
     
    }
}
