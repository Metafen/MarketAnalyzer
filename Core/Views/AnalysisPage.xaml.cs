using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MarketAnalyzer.Core.Services;
using MarketAnalyzer.Core.Models;
using SkiaSharp;
using System.ComponentModel;

namespace MarketAnalyzer.Core.Views;

public partial class AnalysisPage : ContentPage, INotifyPropertyChanged
{
    private readonly BinanceService _binanceService;
    private readonly DatabaseService _db;

    private ISeries[] _series;
    public ISeries[] Series
    {
        get => _series;
        set { _series = value; OnPropertyChanged(nameof(Series)); }
    }

    private Axis[] _xAxes;
    public Axis[] XAxes
    {
        get => _xAxes;
        set { _xAxes = value; OnPropertyChanged(nameof(XAxes)); }
    }

    private Axis[] _yAxes;
    public Axis[] YAxes
    {
        get => _yAxes;
        set { _yAxes = value; OnPropertyChanged(nameof(YAxes)); }
    }

    public AnalysisPage(BinanceService binance)
    {
        InitializeComponent();
        _binanceService = binance;
        _db = new DatabaseService();
        XAxes = new Axis[]
        {
            new Axis
            {
                LabelsRotation = 0,
                TextSize = 12,
                LabelsPaint = new SolidColorPaint(SKColors.LightGray),
                MinStep = 5,
                UnitWidth = 1,
                Padding = new LiveChartsCore.Drawing.Padding(0)
            }
        };

        YAxes = new Axis[]
        {
            new Axis
            {
                Labeler = value => value.ToString("N2") + " $",
                TextSize = 12,
                LabelsPaint = new SolidColorPaint(SKColors.LightGray)
            }
        };

        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Task.Delay(200);
        await LoadChart("BTCUSDC");
    }

    private async Task LoadChart(string symbol)
    {
        List<HistoricalQuote> allData = await _db.GetQuotes(symbol, "4h");
        var ichimokuService = new IchimokuService();

        if (allData == null || !allData.Any()) return;

        
        List<HistoricalQuote> filteredData = allData.OrderBy(q => q.Time).TakeLast(200).ToList();
        int count = filteredData.Count;

        List<FinancialPoint> points = new List<FinancialPoint>();
        for (int i = 0; i < filteredData.Count; i++)
        {
            points.Add(new FinancialPoint
            {
                Date = new DateTime(i),
                High = (double)filteredData[i].High,
                Low = (double)filteredData[i].Low,
                Open = (double)filteredData[i].Open,
                Close = (double)filteredData[i].Close,
            });
        }
        var ichiData = ichimokuService.AnalyzeForChart(filteredData);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            XAxes[0].MinLimit = count - 40;
            XAxes[0].MaxLimit = count;

            Series = new ISeries[]
            {
                new CandlesticksSeries<FinancialPoint>
                {
                    Values = points,
                    Name = symbol,
                    MaxBarWidth = 3,
                    UpFill = new SolidColorPaint(SKColors.ForestGreen),
                    UpStroke = new SolidColorPaint(SKColors.ForestGreen) { StrokeThickness = 2 },
                    DownFill = new SolidColorPaint(SKColors.DarkRed),
                    DownStroke = new SolidColorPaint(SKColors.DarkRed) { StrokeThickness = 2 },
                    DataPadding = new LiveChartsCore.Drawing.LvcPoint(1,0)
                },
                new LineSeries<double?>
                {
                    Values = ichiData.TenkanSen,
                    Name = "Tenkan-sen",
                    Stroke = new SolidColorPaint(SKColors.DodgerBlue) { StrokeThickness = 2 },
                    GeometrySize = 0,
                    Fill = null
                },
                new LineSeries<double?>
                {
                    Values = ichiData.KijunSen,
                    Name = "Kijun-sen",
                    Stroke = new SolidColorPaint(SKColors.Red) { StrokeThickness = 2 },
                    GeometrySize = 0,
                    Fill = null
                },
                new LineSeries<double?>
                {
                    Values = ichiData.SenkouSpanA,
                    Name = "Span A",
                    Stroke = new SolidColorPaint(SKColors.LightGreen) { StrokeThickness = 1 },
                    GeometrySize = 0,
                    Fill = null
                },
                new LineSeries<double?>
                {
                    Values = ichiData.SenkouSpanB,
                    Name = "Span B",
                    Stroke = new SolidColorPaint(SKColors.LightPink) { StrokeThickness = 1 },
                    GeometrySize = 0,
                    Fill = null
                }
            };
            XAxes[0].Labeler = value =>
            {
                int idx = (int)value - 1;
                if (idx >= 0 && idx < filteredData.Count)
                {
                    return filteredData[idx].Time.ToString("dd.MM" + Environment.NewLine + "HH:mm");
                }
                return string.Empty;
            };
        });
    }
    private async void ClearDatabase(object sender, EventArgs e)
    {
        await _db.ClearAllQuotes();
        await DisplayAlert("Sukces", "Baza danych zosta³a wyczyszczona.", "OK");
    }
    private async void CheckRecords(object sender, EventArgs e)
    {
        int count = await _db.GetQuotesCount();

        await DisplayAlert("System", $"Synchronizacja zakoñczona! W bazie jest obecnie: {count} rekordów.", "OK");
    }
    private async void OnSymbolClicked(object sender, EventArgs e)
    {
        Button button = sender as Button;
        string symbol = button.CommandParameter.ToString();
        await LoadChart(symbol);
    }
    private async void OnPrepareDataClicked(object sender, EventArgs e)
    {
        Dictionary<string, int> config = new Dictionary<string, int>
            {
                { "1d", 3 },    // 3 paczki po 1000 = 3000 dni (ca³a historia)
                { "4h", 20 },   // 20 paczek = 20 000 œwieczek (~9 lat)
                { "1h", 10 }    // 10 paczek = 10 000 œwieczek (~1.5 roku)
            };

        String[] symbols = new[] { "BTCUSDC", "ETHUSDC", "SOLUSDC" }; 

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
}