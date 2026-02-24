using Microsoft.Extensions.DependencyInjection;

namespace MauiApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // Global exception handlers
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UNHANDLED EXCEPTION: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");

                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    if (MainPage != null)
                    {
                        await MainPage.DisplayAlert(
                            "Error", 
                            $"An unexpected error occurred: {ex.Message}", 
                            "OK");
                    }
                });
            }
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"UNOBSERVED TASK EXCEPTION: {e.Exception.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack Trace: {e.Exception.StackTrace}");
            e.SetObserved();
        }
    }
}