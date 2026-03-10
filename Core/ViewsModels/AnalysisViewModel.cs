using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MarketAnalyzer.Core.ML;
using MarketAnalyzer.Core.Models;
using MarketAnalyzer.Core.Services;
using SkiaSharp;
using System.Collections.ObjectModel;
using System.Runtime.Versioning;

namespace MarketAnalyzer.Core.ViewsModels
{
    public partial class AnalysisViewModel : ObservableObject
    {
        private readonly DatabaseService _db;
        private readonly MLPredictor _ml;
        private readonly IchimokuService _ichi;
        private readonly BinanceService _binance;

        private IDispatcherTimer _refreshTimer;
        private bool _isMLThinking;
        
        public bool IsMLThinking
        {
            get => _isMLThinking;
            set => SetProperty(ref _isMLThinking, value);
        }

        [ObservableProperty] 
        private ObservableCollection<ISeries> _series = new();
        [ObservableProperty]
        private Axis[] _xAxes = new Axis[] {
            new Axis
            {
                Labeler = v => v.ToString()
            }
        };
        [ObservableProperty]
        private Axis[] _yAxes = new Axis[] { 
            new Axis 
            { 
                Labeler = s => s.ToString("N2") + " $"
            }
        };
        [ObservableProperty] 
        private bool _isBusy;
        [ObservableProperty]
        private string _selectedInterval = "4h";
        [ObservableProperty]
        private string _currentSymbol = "BTCUSDC";
        [ObservableProperty]
        private string _PropabilityText = "NEUTRALNY";

        public ObservableCollection<PredictionResult> DetailedPredictions { get; set; } = new();

        [SupportedOSPlatform("android21.0")]
        public AnalysisViewModel(DatabaseService db, MLPredictor ml, IchimokuService ichi, BinanceService binance)
        {
            _db = db;
            _ml = ml;
            _ichi = ichi;
            _binance = binance;

            StartLiveUpdates();
        }

        [RelayCommand]
        public async Task RunAnalysis(string symbol)
        {
            if (IsBusy) return;
            if(!string.IsNullOrEmpty(symbol)) CurrentSymbol = symbol;

            await LoadChart(CurrentSymbol);

            IsMLThinking = true;

            try
            {
                await Task.Run(async () =>
                {
                    System.Diagnostics.Debug.WriteLine($">>>> START: Analiza dla {CurrentSymbol}");
                     
                    List<HistoricalQuote> quotes = await _db.GetQuotes(CurrentSymbol, SelectedInterval);

                    if (quotes == null || quotes.Count < 60)
                    {
                        System.Diagnostics.Debug.WriteLine($">>>> STOP: Za mało danych w bazie! Jest: {quotes?.Count ?? 0}, wymagane: 60");
                        return;
                    }

                    IchimokuResult fullIchi = _ichi.AnalyzeForChart(quotes);

                    List<QuotePredictionData> trainingData = quotes.SkipLast(1).Select((q, i) => new QuotePredictionData
                    {
                        TenkanSen = (float)(fullIchi.TenkanSen[i] ?? 0),
                        KijunSen = (float)(fullIchi.KijunSen[i] ?? 0),
                        SenkouSpanA = (float)(fullIchi.SenkouSpanA[i] ?? 0),
                        SenkouSpanB = (float)(fullIchi.SenkouSpanB[i] ?? 0),
                        Label = quotes[i + 1].Close > q.Close
                    }).ToList();

                    QuotePredictionData predictionInput = PrepareInput(quotes);
                    PredictionResult finalResult = _ml.Predict(predictionInput);

                    if (finalResult != null)
                    {
                        finalResult.StepName = $"Prognoza {SelectedInterval} (+1)";
                        MainThread.BeginInvokeOnMainThread(() => {
                            DetailedPredictions.Clear();
                        });
                    }

                    QuotePredictionData predictionInput1 = PrepareInput(quotes);
                    PredictionResult res1 = _ml.Predict(predictionInput1);

                    if (res1 != null)
                    {
                        float mood = Preferences.Default.Get("AI_Mood_Factor", 0.8f);
                        float calibratedProb1 = 0.5f + (float)((res1.Probability - 0.5f) * mood);

                        PredictionResult result1 = new PredictionResult
                        {
                            IsUp = calibratedProb1 >= 0.5f, 
                            Probability = Math.Clamp(calibratedProb1, 0.01f, 0.99f),
                            StepName = $"Następna (+1 {SelectedInterval})"
                        };

                        QuotePredictionData predictionInput2 = new QuotePredictionData
                        {
                            TenkanSen = result1.IsUp ? predictionInput1.TenkanSen * 1.005f : predictionInput1.TenkanSen * 0.995f,
                            KijunSen = predictionInput1.KijunSen,
                            SenkouSpanA = predictionInput1.SenkouSpanA,
                            SenkouSpanB = predictionInput1.SenkouSpanB,
                            RelativePricePosition = result1.IsUp ? 0.02f : -0.02f
                        };

                        PredictionResult res2 = _ml.Predict(predictionInput2);
                        if (res2 != null)
                        {
                            float calibratedProb2 = 0.5f + (float)((res2.Probability - 0.5f) * mood);

                            PredictionResult result2 = new PredictionResult
                            {
                                IsUp = calibratedProb2 >= 0.5f,
                                Probability = calibratedProb2,
                                StepName = $"Kolejna (+2 {SelectedInterval})"
                            };

                            

                            if (result1.Probability >= 0.5)
                                result2.Probability = (float)result1.Probability * 0.95f;
                            else
                                result2.Probability = (float)result1.Probability * 1.05f;

                            result2.Probability = Math.Clamp(result2.Probability, 0.01f, 0.99f);

                            

                            MainThread.BeginInvokeOnMainThread(() => {
                                PropabilityText = $"Mood: {mood:P0}";
                                DetailedPredictions.Clear();
                                result1.ConfidenceColor = result1.IsUp ? Colors.LimeGreen : Colors.Red;
                                result2.ConfidenceColor = result2.IsUp ? Colors.LimeGreen : Colors.Red;


                                DetailedPredictions.Add(result1);
                                DetailedPredictions.Add(result2);
                            });
                            System.Diagnostics.Debug.WriteLine($"[TEST MOOD] Aktualna wartość z suwaka: {mood}");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($">>>> BŁĄD: {ex.Message}");
            }
            finally 
            { 
                IsMLThinking = false; 
            }
        }

        private QuotePredictionData PrepareInput(List<HistoricalQuote> quotes)
        {
            IchimokuResult analysis = _ichi.AnalyzeForChart(quotes);
            int lastIdx = quotes.Count - 1;

            return new QuotePredictionData
            {
                TenkanSen = (float)(analysis.TenkanSen[lastIdx] ?? 0),
                KijunSen = (float)(analysis.KijunSen[lastIdx] ?? 0),
                SenkouSpanA = (float)(analysis.SenkouSpanA[lastIdx] ?? 0),
                SenkouSpanB = (float)(analysis.SenkouSpanB[lastIdx] ?? 0),
                RelativePricePosition = (float)((quotes[lastIdx].Close - (decimal)(analysis.SenkouSpanA[lastIdx] ?? 0)) / quotes[lastIdx].Close),
            };
        }

        partial void OnSelectedIntervalChanged(string? value)
        {
            RunAnalysisCommand.Execute(CurrentSymbol);
        }

        private async Task LoadChart(string symbol)
        {
            List<HistoricalQuote> allData = await _db.GetLastQuotes(symbol, SelectedInterval, 200);
            if (allData == null || !allData.Any()) return;

            List<HistoricalQuote> filteredData = allData.OrderBy(q => q.Time).TakeLast(200).ToList();
            IchimokuResult ichiData = _ichi.AnalyzeForChart(filteredData);

            long unitTicks = SelectedInterval switch
            {
                "1h" => TimeSpan.FromMinutes(30).Ticks,
                "4h" => TimeSpan.FromHours(2).Ticks,
                "1d" => TimeSpan.FromHours(12).Ticks,
                _ => TimeSpan.FromHours(1).Ticks
            };

            List<FinancialPoint> candleValues = filteredData.Select(q => new FinancialPoint
            {
                Date = q.Time,
                High = (double)q.High,
                Open = (double)q.Open,
                Close = (double)q.Close,
                Low = (double)q.Low
            }).ToList();

            CandlesticksSeries<FinancialPoint> candleSeries = new CandlesticksSeries<FinancialPoint>
            {
                Values = candleValues,
                UpFill = new SolidColorPaint(SKColors.LimeGreen),
                DownFill = new SolidColorPaint(SKColors.Red),
                UpStroke = new SolidColorPaint(SKColors.LimeGreen, 4),
                DownStroke = new SolidColorPaint(SKColors.Red, 4),
                MaxBarWidth = 12
            };

            LineSeries<DateTimePoint> tenkanSeries = new LineSeries<DateTimePoint>
            {
                Values = filteredData.Select((q, i) => new DateTimePoint(q.Time, ichiData.TenkanSen[i])).ToList(),
                Name = "Tenkan",
                Fill = null,
                GeometrySize = 0,
                Stroke = new SolidColorPaint(SKColors.DodgerBlue, 2)
            };
            LineSeries<DateTimePoint> kijunSeries = new LineSeries<DateTimePoint>
            {
                Values = filteredData.Select((q, i) => new DateTimePoint(q.Time, ichiData.KijunSen[i])).ToList(),
                Name = "Kijun",
                Fill = null,
                GeometrySize = 0,
                Stroke = new SolidColorPaint(SKColors.OrangeRed, 2)
            };

            LineSeries<DateTimePoint> spanASeries = new LineSeries<DateTimePoint>
            {
                Values = filteredData.Select((q, i) => new DateTimePoint(q.Time, ichiData.SenkouSpanA[i])).ToList(),
                Name = "Span A",
                GeometrySize = 0,
                Stroke = new SolidColorPaint(SKColors.LimeGreen.WithAlpha(150), 1),
                Fill = null
            };

            LineSeries<DateTimePoint> spanBSeries = new LineSeries<DateTimePoint>
            {
                Values = filteredData.Select((q, i) => new DateTimePoint(q.Time, ichiData.SenkouSpanB[i])).ToList(),
                Name = "Span B",
                GeometrySize = 0,
                Stroke = new SolidColorPaint(SKColors.Red.WithAlpha(150), 1),
                Fill = null
            };

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                System.Diagnostics.Debug.WriteLine($"DEBUG: SpanA[last]: {ichiData.SenkouSpanA.LastOrDefault()}, SpanB[last]: {ichiData.SenkouSpanB.LastOrDefault()}");
                Series.Clear();

                Series.Add(candleSeries);
                Series.Add(tenkanSeries);
                Series.Add(kijunSeries);
                Series.Add(spanASeries);
                Series.Add(spanBSeries);

                XAxes = new Axis[] {
                    new Axis {
                        Labeler = v => new DateTime((long)v).ToString("MM/dd HH:mm"),
                        UnitWidth = unitTicks,
        
                        MinLimit = filteredData.Last().Time.Ticks - (unitTicks * 40),
                        MaxLimit = filteredData.Last().Time.Ticks + (unitTicks * 2)
                    }
                };

                YAxes = new Axis[] { new Axis { Labeler = s => s.ToString("N0") + " $" } };
            });
        }
        
        private void StartLiveUpdates()
        {
            if (_refreshTimer != null) return;
            _refreshTimer = Application.Current.Dispatcher.CreateTimer();
            _refreshTimer.Interval = TimeSpan.FromMinutes(1);
            _refreshTimer.Tick += async (s, e) =>
            {
                if (!IsBusy)
                {
                    List<HistoricalQuote> newData = await _binance.GetBinanceData(CurrentSymbol, SelectedInterval, 1);
                    if (newData.Any() && newData != null)
                    {
                        HistoricalQuote newQuote = newData.First();

                        await _db.SaveQuotes(newData);

                        await MainThread.InvokeOnMainThreadAsync(async () =>
                        {
                            await LoadChart(CurrentSymbol);
                            await RunAnalysisCommand.ExecuteAsync(CurrentSymbol);
                        });
                    }
                }
            };
            _refreshTimer.Start();
        }

        [RelayCommand]
        public async Task ClearDb() => await _db.ClearAllQuotes();
        [RelayCommand]
        public async Task InitialLoad(string symbol)
        { 
            await LoadChart(symbol ?? "BTCUSDC");
        }
        [RelayCommand]
        public async Task ChangeInterval(string interval)
        {
            SelectedInterval = interval;
            IsBusy = true;

            try
            {
                List<HistoricalQuote> latest = await _binance.GetBinanceData(CurrentSymbol, SelectedInterval, 1);
                if (latest.Any())
                {
                    await _db.SaveQuotes(latest);
                }

                await RunAnalysisCommand.ExecuteAsync(CurrentSymbol);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}