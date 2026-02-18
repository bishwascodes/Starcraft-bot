using MauiApp.ViewModels;

namespace MauiApp.Views;

public partial class BotDashboardPage : ContentPage
{
    public BotDashboardPage(BotDashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
