using MauiApp.ViewModels;

namespace MauiApp.Views;

public partial class LiveDashboardPage : ContentPage
{
    public LiveDashboardPage(LiveDashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
