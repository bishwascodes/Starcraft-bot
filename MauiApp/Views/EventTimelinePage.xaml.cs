using MauiApp.ViewModels;

namespace MauiApp.Views;

public partial class EventTimelinePage : ContentPage
{
    public EventTimelinePage(EventTimelineViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
