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

public class SignalRService : ISignalRService
{
    private HubConnection? _hubConnection;
    private readonly string _hubUrl;
    private bool _isDisposed;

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
                await _hubConnection.DisposeAsync();
            }

            _hubConnection = new HubConnectionBuilder()
                .WithUrl(_hubUrl)
                .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10) })
                .Build();

            _hubConnection.On<GameStateModel>("ReceiveGameState", (state) =>
            {
                try
                {
                    GameStateReceived?.Invoke(this, state);
                }
                catch
                {
                    // Ignore errors in event handlers
                }
            });

            _hubConnection.Reconnecting += (error) =>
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

            _hubConnection.Reconnected += async (connectionId) =>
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

            _hubConnection.Closed += (error) =>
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
            try
            {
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
                ConnectionChanged?.Invoke(this, false);
            }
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

    public void Dispose()
    {
        _isDisposed = true;
        _ = DisconnectAsync();
    }
}
