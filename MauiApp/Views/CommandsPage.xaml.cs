using MauiApp.ViewModels;

namespace MauiApp.Views;

public partial class CommandsPage : ContentPage
{
    public CommandsPage(CommandsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
