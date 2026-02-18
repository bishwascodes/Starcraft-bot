using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiApp.Services;

namespace MauiApp.ViewModels;

public partial class CommandsViewModel : ObservableObject
{
    private readonly IBotApiService _botApiService;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private Color _statusColor = Colors.Gray;

    [ObservableProperty]
    private string _lastCommand = "";

    public CommandsViewModel(IBotApiService botApiService)
    {
        _botApiService = botApiService;
    }

    [RelayCommand]
    private async Task SendCommandAsync(string command)
    {
        if (IsBusy || string.IsNullOrEmpty(command))
            return;

        IsBusy = true;
        LastCommand = command;
        StatusMessage = $"Sending '{command}'...";
        StatusColor = Colors.Orange;

        try
        {
            var success = await _botApiService.SendCommandAsync(command);

            if (success)
            {
                StatusMessage = $"✓ '{command}' sent successfully!";
                StatusColor = Colors.LimeGreen;
            }
            else
            {
                StatusMessage = $"✗ Failed to send '{command}'";
                StatusColor = Colors.Red;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            StatusColor = Colors.Red;
        }
        finally
        {
            IsBusy = false;
        }

        // Clear status message after 3 seconds
        await Task.Delay(3000);
        if (!IsBusy)
        {
            StatusMessage = "";
            StatusColor = Colors.Gray;
        }
    }
}
