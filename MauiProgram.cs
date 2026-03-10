using LiveChartsCore.SkiaSharpView.Maui;
using MarketAnalyzer.Core.Helpers;
using MarketAnalyzer.Core.ML;
using MarketAnalyzer.Core.Services;
using MarketAnalyzer.Core.Views;
using MarketAnalyzer.Core.ViewsModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;
using System.Net.Http;

namespace MarketAnalyzer
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder.Services.AddHttpClient<BinanceService>(client => {
                client.BaseAddress = new Uri(Constants.BinanceBaseUrl);
            });

            builder.Services.AddHttpClient<SentimentService>(client => {
                client.BaseAddress = new Uri(Constants.FearAndGreedUrl);
            });

            builder.Services.AddSingleton<DatabaseService>();
            builder.Services.AddSingleton<MLPredictor>();
            builder.Services.AddSingleton<IchimokuService>();

            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<MainViewModel>();
            builder.Services.AddTransient<AnalysisPage>();
            builder.Services.AddTransient<AnalysisViewModel>();
            builder.Services.AddTransient<ProfilePage>();
            builder.Services.AddTransient<SettingsViewModel>();

            builder
                .UseMauiApp<App>()
                .UseSkiaSharp()
                .UseLiveCharts()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
