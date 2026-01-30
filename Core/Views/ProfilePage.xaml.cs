using MarketAnalyzer.Core.ML;
using MarketAnalyzer.Core.Models;
using MarketAnalyzer.Core.Services;
using System.ComponentModel;

namespace MarketAnalyzer.Core.Views;

public partial class ProfilePage : ContentPage, INotifyPropertyChanged
{
    private readonly BinanceService _binanceService;
    private readonly DatabaseService _db;
    public ProfilePage()
	{
		InitializeComponent();
        var client = new HttpClient();
        _binanceService = new BinanceService(client);
        _db = new DatabaseService();
        BindingContext = this;
    }
	private async void OnSaleBalanceClicked(object sender, EventArgs e)
	{
		var storage = new StorageService();
		await storage.SaveSecureData("UserBalance", "10000");
        await DisplayAlert("Sukces", "Saldo zapisane", "OK");
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        ((Button)sender).IsEnabled = false;

        try
        {
            var data = await _binanceService.GetBinanceData("BTCUSDC", "4h");

            if (data.Any() && data != null)
            {
                var ichimokuService = new IchimokuService();
                var result = ichimokuService.GetCurrentTrend(data);

                var lastPrice = data.Last().Close;
                PriceLabel.Text = $"Aktualna cena BTC: {lastPrice:N2}$";

                if (result.OverallTrend == "Byczy")
                {
                    TrendLabel.Text = result.OverallTrend;
                    TrendLabel.TextColor = Color.FromArgb("#00FFA3");
                }
                else if (result.OverallTrend == "NiedŸwiedzi")
                {
                    TrendLabel.Text = result.OverallTrend;
                    TrendLabel.TextColor = Color.FromArgb("#FE1716");
                }
                else
                {
                    TrendLabel.TextColor = Color.FromArgb("#722ED1");
                    TrendLabel.Text = result.OverallTrend;
                }

            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("B³¹d", "Nie uda³o siê pobraæ danych: " + ex.Message, "OK");
        }
        finally
        {
            ((Button)sender).IsEnabled = true;
        }
    }
    private async void DownloadHistory(object sender, EventArgs e)
    {
        long? lastTimestamp = null;
        int totalDownloaded = 0;

        for (int i = 0; i < 10; i++)
        {
            var data = await _binanceService.GetBinanceData("BTCUSDC", "4h", 1000, lastTimestamp);

            if (data.Count == 0) break;
            await _db.SaveQuotes(data);

            totalDownloaded += data.Count;

            var oldestCandle = data.OrderBy(d => d.Time).First();
            lastTimestamp = new DateTimeOffset(oldestCandle.Time).ToUnixTimeMilliseconds() - 1;
        }
        await DisplayAlert("Sukces", $"Pobrano historyczne dane: {totalDownloaded} œwiec.", "OK");
    }
    private async void CalcPrediction(object sender, EventArgs e)
    {
        //MLBusyIndicator.IsRunning = false;
        //MLBusyIndicator.IsVisible = false;
        try
        {
            if (sender is Button btn) btn.IsEnabled = false;

            IchimokuService ichimokuService = new IchimokuService();
            MLPredictor mlP = new MLPredictor();

            var allQuotes = await _db.GetQuotes("BTCUSDC", "4h");
            if (allQuotes.Count < 60) return;

            List<QuotePredictionData> trainingSet = ichimokuService.CreateMLTrainingSet(allQuotes);
            var watch = System.Diagnostics.Stopwatch.StartNew();

            await Task.Run(() => mlP.TrainModel(trainingSet));

            var elapsedMS = watch.ElapsedMilliseconds;

            var fullAnalysis = ichimokuService.AnalyzeForChart(allQuotes);
            int lastIdx = allQuotes.Count - 1;
            bool prevBelow = fullAnalysis.TenkanSen[lastIdx - 1] < fullAnalysis.KijunSen[lastIdx - 1];
            bool currentAbove = fullAnalysis.TenkanSen[lastIdx] > fullAnalysis.KijunSen[lastIdx];

            var currentInput = new QuotePredictionData
            {
                TenkanSen = (float)(fullAnalysis.TenkanSen[lastIdx] ?? 0),
                KijunSen = (float)(fullAnalysis.KijunSen[lastIdx] ?? 0),
                SenkouSpanA = (float)(fullAnalysis.SenkouSpanA[lastIdx] ?? 0),
                SenkouSpanB = (float)(fullAnalysis.SenkouSpanB[lastIdx] ?? 0),
                RelativePricePosition = (float)allQuotes[lastIdx].Close - (float)(fullAnalysis.SenkouSpanA[lastIdx] ?? 0),
                TenkanKijunCross = (prevBelow && currentAbove) ? 1f : 0f
            };

            bool isUp = mlP.Predict(currentInput);

            TrendLabel.Text = isUp ? "AI Progrnoza: WZROST(UP)" : "AI Prognoza: SPADEK(DOWN)";
            TrendLabel.TextColor = isUp ? Colors.LimeGreen : Colors.OrangeRed;

            await DisplayAlert("ML Status", $"Model wytrenowany w {elapsedMS}ms!", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("B³¹d ML", ex.Message, "OK");
        }
        finally
        {
            if (sender is Button btn) btn.IsEnabled = true;
            //MLBusyIndicator.IsRunning = false;
            //MLBusyIndicator.IsVisible = false;
        }
    }
    private async void OnPrepareDataClicked(object sender, EventArgs e)
    {
        var config = new Dictionary<string, int>
            {
                { "1d", 3 },    // 3 paczki po 1000 = 3000 dni (ca³a historia)
                { "4h", 20 },   // 20 paczek = 20 000 œwieczek (~9 lat)
                { "1h", 10 }    // 10 paczek = 10 000 œwieczek (~1.5 roku)
            };

        var symbols = new[] { "BTCUSDC", "ETHUSDC", "SOLUSDC" };

        foreach (var symbol in symbols)
        {
            foreach (var entry in config)
            {
                string interval = entry.Key;
                int batches = entry.Value;
                long? lastTimestamp = null;

                for (int i = 0; i < batches; i++)
                {
                    var data = await _binanceService.GetBinanceData(symbol, interval, 1000, lastTimestamp);
                    if (data == null || data.Count == 0) break;

                    data.ForEach(d =>
                    {
                        d.Symbol = symbol;
                        d.Interval = interval;

                        if (d.Time == default)
                        {
                            d.Time = DateTime.Now;
                        }
                    });
                    await _db.SaveQuotes(data);

                    var oldest = data.OrderBy(d => d.Time).First();
                    lastTimestamp = new DateTimeOffset(oldest.Time).ToUnixTimeMilliseconds() - 1;
                }
            }
        }
        await DisplayAlert("Sukces", "Baza danych zasilona kompletem danych cyklicznych!", "OK");
    }
    private async void CheckRecords(object sender, EventArgs e)
    {
        int count = await _db.GetQuotesCount();

        await DisplayAlert("System", $"Synchronizacja zakoñczona! W bazie jest obecnie: {count} rekordów.", "OK");
    }
    private async void ClearDatabase(object sender, EventArgs e)
    {
        await _db.ClearAllQuotes();
        await DisplayAlert("Sukces", "Baza danych zosta³a wyczyszczona.", "OK");
    }
}