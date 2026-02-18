using MauiApp.ViewModels;

namespace MauiApp.Views;

public partial class StrategyControlPage : ContentPage
{
    public StrategyControlPage(StrategyControlViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
