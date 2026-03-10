using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarketAnalyzer.Core.Services;
using MarketAnalyzer.Core.ML;
using MarketAnalyzer.Core.Models;

namespace MarketAnalyzer.Core.ViewsModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly BinanceService _binanceService;
        private readonly DatabaseService _db;
        private readonly IchimokuService _ichimokuService;
        private readonly MLPredictor _ml;

        [ObservableProperty]
        private float _aimMoodFactor;

        [ObservableProperty]
        private string _moodDescription;

        [ObservableProperty]
        private string _statusText = "Baza danych: Nie sprawdzono";

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged(nameof(IsNotBusy));
                }
            }
        }

        public bool IsNotBusy => !IsBusy;

        public SettingsViewModel(MLPredictor ml)
        {
            _ml = ml;
            HttpClient client = new HttpClient();
            _binanceService = new BinanceService(client);
            _db = new DatabaseService();
            _ichimokuService = new IchimokuService();

            _aimMoodFactor = Preferences.Default.Get("AI_Mood_Factor", 0.8f);
            UpdateMoodDescription();
        }

        partial void OnAimMoodFactorChanged(float value)
        {
            Preferences.Default.Set("AI_Mood_Factor", value);
            UpdateMoodDescription();
        }

        private void UpdateMoodDescription()
        {
            if (AimMoodFactor > 0.85f) MoodDescription = "Tryb: Agresywny (Wysokie zaufanie)";
            else if (AimMoodFactor < 0.65f) MoodDescription = "Tryb: Konserwatywny (Ostrożny)";
            else MoodDescription = "Tryb: Zrównoważony";
        }

        [RelayCommand]
        private async Task CheckDbStatus()
        {
            int count = await _db.GetQuotesCount();
            StatusText = $"W bazie jest obecnie: {count} rekordów.";
        }

        [RelayCommand]
        private async Task RefillDatabase()
        {
            IsBusy = true;
            try
            {
                string[] config = new[] { "1d", "4h", "1h" };
                string[] symbols = new[] { "BTCUSDC", "ETHUSDC", "SOLUSDC" };
                int batchesPerPair = 10;

                foreach (var symbol in symbols)
                {
                    foreach (var interval in config)
                    {
                        long? lastTimestamp = null;

                        for (int i = 0; i < batchesPerPair; i++)
                        {
                            List<HistoricalQuote> data = await _binanceService.GetBinanceData(symbol, interval, 1000, lastTimestamp);

                            if (data != null && data.Any())
                            {
                                data.ForEach(d => { d.Symbol = symbol; d.Interval = interval; });
                                await _db.SaveQuotes(data);

                                DateTime oldestDate = data.Min(x => x.Time);
                                lastTimestamp = ((DateTimeOffset)oldestDate).ToUnixTimeMilliseconds() - 1;

                                await Task.Delay(50);
                            }
                            else break;
                        }
                    }
                }
                await CheckDbStatus();
            }
            catch (Exception ex)
            {
                StatusText = $"Błąd: {ex.Message}";
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task TrainModel()
        {
            IsBusy = true;
            try
            {
                List<HistoricalQuote> allQuotes = await _db.GetAllQuotes();
                int dataCount = allQuotes.Count();
                if (allQuotes.Count < 60) return;

                List<QuotePredictionData> trainingSet = _ichimokuService.CreateMLTrainingSet(allQuotes);

                await Task.Run(() => _ml.TrainModel(trainingSet));

                StatusText = $"Model został wytrenowany na {dataCount} danych z bazy.";
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task ClearDatabase()
        {
            await _db.ClearAllQuotes();
            await CheckDbStatus();
        }
    }
}