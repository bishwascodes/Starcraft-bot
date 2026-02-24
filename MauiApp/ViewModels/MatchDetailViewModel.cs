using CommunityToolkit.Mvvm.ComponentModel;
using MauiApp.Models;

namespace MauiApp.ViewModels;

/// <summary>
/// ViewModel for match detail page
/// </summary>
[QueryProperty(nameof(Match), "Match")]
public partial class MatchDetailViewModel : ObservableObject
{
    [ObservableProperty]
    private MatchModel? _match;

    [ObservableProperty]
    private string _formattedDuration = string.Empty;

    [ObservableProperty]
    private string _resultColor = "#808080";

    partial void OnMatchChanged(MatchModel? value)
    {
        if (value != null)
        {
            FormattedDuration = value.DurationSeconds.HasValue
                ? TimeSpan.FromSeconds(value.DurationSeconds.Value).ToString(@"mm\:ss")
                : "Ongoing";

            ResultColor = value.Result switch
            {
                "Win" => "#4CAF50",  // Green
                "Loss" => "#F44336", // Red
                _ => "#FF9800"       // Orange (Ongoing)
            };
        }
    }
}
