using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using MarketAnalyzer.Core.Models;
using MarketAnalyzer.Core.Services;
using System.Diagnostics;

namespace MarketAnalyzer.Core.ViewsModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly BinanceService _binance;
        private readonly SentimentService _sentiment;

        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private string _fgNow = "0";
        [ObservableProperty] private string _fgStatus = "Neutralny";
        [ObservableProperty] private string _fgYesterday = "---";
        [ObservableProperty] private string _fgLastWeek = "---";
        [ObservableProperty] private string _fgMonth = "---";
        [ObservableProperty] private Color _statusColor = Colors.Blue;

        public ObservableCollection<CryptoSummary> CryptoPrices { get; } = new();

        public MainViewModel(BinanceService binance, SentimentService sentiment)
        {
            _binance = binance;
            _sentiment = sentiment;

            _ = RefreshDashboardAsync();

            Task.Run(async () => await RefreshDashboardAsync());

            IDispatcherTimer timer = Application.Current.Dispatcher.CreateTimer();
            timer.Interval = TimeSpan.FromSeconds(30);
            timer.Tick += async (s, e) => await RefreshDashboardAsync();
            timer.Start();
        }

        [RelayCommand]
        public async Task RefreshDashboardAsync()
        {
            if (IsBusy) return;
            IsBusy = true;

            try
            {
                var sentiment = await _sentiment.GetSentimentHistory();

                if (sentiment != null && sentiment.Count >= 31)
                {
                    FgNow = sentiment[0].Value;
                    FgStatus = sentiment[0].Status;

                    FgYesterday = sentiment[1].Value;

                    FgLastWeek = sentiment[7].Value;

                    FgMonth = sentiment[30].Value;

                    UpdateStatusColor();
                }

                await LoadPrices();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MainViewModel] Błąd: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void UpdateStatusColor()
        {
            if (float.TryParse(FgNow, out float val))
            {
                System.Diagnostics.Debug.WriteLine($"Przeliczam kolor dla wartości: {val}");

                if (val <= 30)
                    StatusColor = Color.FromArgb("#FF0000");
                else if (val <= 70)
                    StatusColor = Color.FromArgb("#FFCC00");
                else
                    StatusColor = Color.FromArgb("#00FF00");
            }
            else
            {
                StatusColor = Colors.White;
            }
        }

        public async Task LoadPrices()
        {
            var symbols = new[] { "BTCUSDC", "ETHUSDC", "SOLUSDC" };

            foreach (var s in symbols)
            {
                try
                {
                    var data = await _binance.GetBinanceData(s, "1h", 25);

                    if (data != null && data.Count >= 25)
                    {
                        var currentPrice = (double)data.Last().Close;
                        var oldPrice = (double)data.First().Close;
                        double change24h = ((currentPrice - oldPrice) / oldPrice) * 100;

                        string cleanSymbol = s.Replace("USDC", "");

                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            var existing = CryptoPrices.FirstOrDefault(x => x.Symbol == cleanSymbol);
                            if (existing != null)
                            {
                                existing.Price = currentPrice;
                                existing.PercentChange = change24h;
                            }
                            else
                            {
                                CryptoPrices.Add(new CryptoSummary
                                {
                                    Symbol = cleanSymbol,
                                    Price = currentPrice,
                                    PercentChange = change24h
                                });
                            }
                            Debug.WriteLine($"[UI] Dodano/Zaktualizowano: {cleanSymbol}. Stan listy: {CryptoPrices.Count}");
                        });
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[MainViewModel] Błąd LoadPrices dla {s}: {ex.Message}");
                }
            }
        }
    }
}