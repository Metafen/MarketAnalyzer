using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;
using LiveChartsCore.SkiaSharpView.Maui;
using MarketAnalyzer.Core.Services;
using MarketAnalyzer.Core.Helpers;
using MarketAnalyzer.Core.ViewsModels;
using System.Reflection.Metadata;

namespace MarketAnalyzer
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.Services.AddSingleton<BinanceService>(bs =>
            {
                HttpClient http = new HttpClient
                { 
                    BaseAddress = new Uri(Constants.BinanceBaseUrl)
                };
                return new BinanceService(http);
            });

            builder.Services.AddSingleton<SentimentService>(ss =>
            {
                HttpClient http = new HttpClient
                {
                    BaseAddress = new Uri(Constants.FearAndGreedUrl)
                };
                return new SentimentService(http);
            });

            builder.Services.AddTransient<MainViewModel>();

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
