using MarketAnalyzer.Core.Models;

namespace MarketAnalyzer.Core.Services
{
    public class IchimokuService
    {
        private decimal CalculateMidPrice(List<HistoricalQuote> candles)
        {
            decimal highestHigh = candles.Max(c => c.High);
            decimal lowestLow = candles.Min(c => c.Low);

            return (highestHigh + lowestLow) / 2;
        }
        public IchimokuResult AnalyzeForChart(List<HistoricalQuote> candles)
        {
            IchimokuResult result = new IchimokuResult();
            if (candles.Count < 52) return result;

            for (int i = 0; i < candles.Count; i++)
            {
                double? t = i >= 8 ? (double?)CalculateMidPrice(candles.GetRange(i - 8, 9)) : null;
                double? k = i >= 25 ? (double?)CalculateMidPrice(candles.GetRange(i - 25, 26)) : null;
                double? sB = i >= 51 ? (double?)CalculateMidPrice(candles.GetRange(i - 51, 52)) : null;
                double? sA = (t != null && k != null) ? (t + k) / 2 : null;

                result.TenkanSen.Add(t);
                result.KijunSen.Add(k);
                result.SenkouSpanB.Add(sB);
                result.SenkouSpanA.Add(sA);
            }

            double lastPrice = (double)candles.Last().Close;
            double? lastA = result.SenkouSpanA.Last();
            double? lastB = result.SenkouSpanB.Last();

            if (lastPrice > lastA && lastPrice > lastB) result.OverallTrend = "Byczy";
            else if (lastPrice < lastA && lastPrice < lastB) result.OverallTrend = "Niedźwiedzi";

                return result;
        }
        public IchimokuResult GetCurrentTrend(List<HistoricalQuote> candles)
        {
            IchimokuResult fullAnalysis = AnalyzeForChart(candles);
            return new IchimokuResult
            {
                OverallTrend = fullAnalysis.OverallTrend,
                TenkanSen = new List<double?> { fullAnalysis.TenkanSen.LastOrDefault() },
                KijunSen = new List<double?> { fullAnalysis.KijunSen.LastOrDefault() }
            };
        }
        public List<QuotePredictionData> CreateMLTrainingSet(List<HistoricalQuote> candles)
        {
            List<QuotePredictionData> trainingSet = new List<QuotePredictionData>();
            IchimokuResult ichi = AnalyzeForChart(candles);

            for(int i = 52; i < candles.Count - 5; i++)
            {
                float currentPrice = (float)candles[i].Close;
                float futurePrice = (float)candles[i + 5].Close;
                bool isCrossed = false;

                if (i > 0)
                {
                    bool prevBelow = ichi.TenkanSen[i - 1] < ichi.KijunSen[i - 1];
                    bool currentAbove = ichi.TenkanSen[i] > ichi.KijunSen[i];
                    isCrossed = prevBelow && currentAbove;
                }

                trainingSet.Add(new QuotePredictionData
                {
                    TenkanSen = (float)(ichi.TenkanSen[i] ?? 0),
                    KijunSen = (float)(ichi.KijunSen[i] ?? 0),
                    SenkouSpanA = (float)(ichi.SenkouSpanA[i] ?? 0),
                    SenkouSpanB = (float)(ichi.SenkouSpanB[i] ?? 0),
                    TenkanKijunCross = isCrossed ? 1f : 0f,

                    RelativePricePosition = currentPrice - (float)(ichi.SenkouSpanA[i] ?? 0),

                    Label = futurePrice > currentPrice * 1.001f
                });
            }
            return trainingSet;
        }
    }
}
 