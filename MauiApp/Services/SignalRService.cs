using Microsoft.AspNetCore.SignalR.Client;
using MauiApp.Models;

namespace MauiApp.Services;

public interface ISignalRService
{
    bool IsConnected { get; }
    event EventHandler<GameStateModel>? GameStateReceived;
    event EventHandler<bool>? ConnectionChanged;
    Task ConnectAsync();
    Task DisconnectAsync();
}

public class SignalRService : ISignalRService, IAsyncDisposable
{
    private HubConnection? _hubConnection;
    private readonly string _hubUrl;
    private bool _isDisposed;

    // Store handler references for proper cleanup
    private Func<Exception?, Task>? _reconnectingHandler;
    private Func<string?, Task>? _reconnectedHandler;
    private Func<Exception?, Task>? _closedHandler;
    private Action<GameStateModel>? _gameStateHandler;

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;

    public event EventHandler<GameStateModel>? GameStateReceived;
    public event EventHandler<bool>? ConnectionChanged;

    public SignalRService()
    {
#if ANDROID
        _hubUrl = "http://10.0.2.2:5000/hubs/gamestate";
#elif IOS || MACCATALYST
        _hubUrl = "http://localhost:5000/hubs/gamestate";
#else
        _hubUrl = "http://localhost:5000/hubs/gamestate";
#endif
    }

    public async Task ConnectAsync()
    {
        if (_isDisposed)
            return;

        if (_hubConnection?.State == HubConnectionState.Connected)
            return;

        try
        {
            // Dispose existing connection if any
            if (_hubConnection != null)
            {
                await CleanupHubConnectionAsync();
            }

            _hubConnection = new HubConnectionBuilder()
                .WithUrl(_hubUrl)
                .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10) })
                .Build();

            // Store handler reference for proper cleanup
            _gameStateHandler = (state) =>
            {
                try
                {
                    GameStateReceived?.Invoke(this, state);
                }
                catch
                {
                    // Ignore errors in event handlers
                }
            };

            _hubConnection.On<GameStateModel>("ReceiveGameState", _gameStateHandler);

            // Store handler references for cleanup
            _reconnectingHandler = (error) =>
            {
                try
                {
                    ConnectionChanged?.Invoke(this, false);
                }
                catch
                {
                    // Ignore errors in event handlers
                }
                return Task.CompletedTask;
            };

            _reconnectedHandler = async (connectionId) =>
            {
                try
                {
                    ConnectionChanged?.Invoke(this, true);
                    await SubscribeToUpdatesAsync();
                }
                catch
                {
                    // Ignore errors in event handlers
                }
            };

            _closedHandler = (error) =>
            {
                try
                {
                    ConnectionChanged?.Invoke(this, false);
                }
                catch
                {
                    // Ignore errors in event handlers
                }
                return Task.CompletedTask;
            };

            _hubConnection.Reconnecting += _reconnectingHandler;
            _hubConnection.Reconnected += _reconnectedHandler;
            _hubConnection.Closed += _closedHandler;

            await _hubConnection.StartAsync();
            await SubscribeToUpdatesAsync();
            ConnectionChanged?.Invoke(this, true);
        }
        catch (Exception)
        {
            ConnectionChanged?.Invoke(this, false);
            throw;
        }
    }

    public async Task DisconnectAsync()
    {
        if (_hubConnection != null && !_isDisposed)
        {
            await CleanupHubConnectionAsync();
        }
    }

    private async Task CleanupHubConnectionAsync()
    {
        if (_hubConnection == null)
            return;

        try
        {
            // Unsubscribe from events to prevent memory leaks
            if (_reconnectingHandler != null)
                _hubConnection.Reconnecting -= _reconnectingHandler;
            if (_reconnectedHandler != null)
                _hubConnection.Reconnected -= _reconnectedHandler;
            if (_closedHandler != null)
                _hubConnection.Closed -= _closedHandler;

            // Remove the handler registration
            if (_gameStateHandler != null)
            {
                _hubConnection.Remove("ReceiveGameState");
            }

            await _hubConnection.StopAsync();
            await _hubConnection.DisposeAsync();
        }
        catch
        {
            // Ignore disconnect errors
        }
        finally
        {
            _hubConnection = null;
            _reconnectingHandler = null;
            _reconnectedHandler = null;
            _closedHandler = null;
            _gameStateHandler = null;
            ConnectionChanged?.Invoke(this, false);
        }
    }

    private async Task SubscribeToUpdatesAsync()
    {
        if (_hubConnection?.State == HubConnectionState.Connected)
        {
            try
            {
                await _hubConnection.InvokeAsync("SubscribeToUpdates");
            }
            catch
            {
                // Ignore subscription errors
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        await DisconnectAsync();
    }

    public void Dispose()
    {
        // Synchronous dispose for backwards compatibility
        // This will block, but ensures proper cleanup
        if (_isDisposed)
            return;

        _isDisposed = true;
        DisconnectAsync().GetAwaiter().GetResult();
    }
}
