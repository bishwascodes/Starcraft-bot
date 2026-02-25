using Microsoft.Extensions.Logging;
using MauiApp.Services;
using MauiApp.ViewModels;
using MauiApp.Views;
using Microcharts.Maui;
using CommunityToolkit.Maui;

namespace MauiApp
{
    public static class MauiProgram
    {
        public static Microsoft.Maui.Hosting.MauiApp CreateMauiApp()
        {
            var builder = Microsoft.Maui.Hosting.MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
                .UseMicrocharts(); // Add Microcharts support

            // Register Core Services
            builder.Services.AddSingleton<IConnectivity>(Connectivity.Current);

            // Get API URL based on platform
            var apiUrl = GetApiUrl();

            // Register API Services with HttpClient
            builder.Services.AddHttpClient<IBotApiService, BotApiService>(client =>
            {
                client.BaseAddress = new Uri(apiUrl);
                client.Timeout = TimeSpan.FromSeconds(10);
            });

            builder.Services.AddHttpClient<IMatchApiService, MatchApiService>(client =>
            {
                client.BaseAddress = new Uri(apiUrl);
                client.Timeout = TimeSpan.FromSeconds(10);
            });

            builder.Services.AddHttpClient<IEventApiService, EventApiService>(client =>
            {
                client.BaseAddress = new Uri(apiUrl);
                client.Timeout = TimeSpan.FromSeconds(10);
            });

            // Register SignalR Service
            builder.Services.AddSingleton<ISignalRService, SignalRService>();

            // Register Data Services (Preferences-based - faster than SQLite)
            builder.Services.AddSingleton<IMatchCacheService, MatchCacheService>();
            builder.Services.AddSingleton<ISimpleMatchRepository, SimpleMatchRepository>();
            builder.Services.AddSingleton<MauiApp.Services.StrategyService>();

            // Register ViewModels
            builder.Services.AddTransient<MainViewModel>();
            builder.Services.AddTransient<BotDashboardViewModel>();
            builder.Services.AddTransient<DashboardViewModel>();
            builder.Services.AddTransient<HistoryViewModel>();
            builder.Services.AddTransient<AnalyticsViewModel>();
            builder.Services.AddTransient<MatchDetailViewModel>();
            builder.Services.AddTransient<LiveDashboardViewModel>();
            builder.Services.AddTransient<StrategyControlViewModel>();
            builder.Services.AddTransient<EventTimelineViewModel>();
            builder.Services.AddTransient<SettingsViewModel>();

            // Register Pages
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<BotDashboardPage>();
            builder.Services.AddTransient<DashboardPage>();
            builder.Services.AddTransient<HistoryPage>();
            builder.Services.AddTransient<AnalyticsPage>();
            builder.Services.AddTransient<LiveDashboardPage>();
            builder.Services.AddTransient<StrategyControlPage>();
            builder.Services.AddTransient<EventTimelinePage>();
            builder.Services.AddTransient<SettingsPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        private static string GetApiUrl()
        {
#if ANDROID
            // On Android emulator, use 10.0.2.2 to access host machine
            return "http://10.0.2.2:5000";
#elif IOS || MACCATALYST
            // On iOS simulator, localhost works
            return "http://localhost:5000";
#else
            // On Windows/other platforms
            return "http://localhost:5000";
#endif
        }
    }
}
