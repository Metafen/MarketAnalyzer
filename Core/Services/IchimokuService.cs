using MarketAnalyzer.Core.Models;

namespace MarketAnalyzer.Core.Services
{
    public class IchimokuService
    {
        private decimal CalculateMidPrice(List<HistoricalQuote> candles)
        {
            var highestHigh = candles.Max(c => c.High);
            var lowestLow = candles.Min(c => c.Low);

            return (highestHigh + lowestLow) / 2;
        }
        public IchimokuResult AnalyzeForChart(List<HistoricalQuote> candles)
        {
            var result = new IchimokuResult();
            if (candles.Count < 52) return result;

            for (int i = 0; i < candles.Count; i++)
            {
                var t = i >= 8 ? (double?)CalculateMidPrice(candles.GetRange(i - 8, 9)) : null;
                var k = i >= 25 ? (double?)CalculateMidPrice(candles.GetRange(i - 25, 26)) : null;
                var sB = i >= 51 ? (double?)CalculateMidPrice(candles.GetRange(i - 51, 52)) : null;
                var sA = (t != null && k != null) ? (t + k) / 2 : null;

                result.TenkanSen.Add(t);
                result.KijunSen.Add(k);
                result.SenkouSpanB.Add(sB);
                result.SenkouSpanA.Add(sA);
            }

            var lastPrice = (double)candles.Last().Close;
            var lastA = result.SenkouSpanA.Last();
            var lastB = result.SenkouSpanB.Last();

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
            var trainingSet = new List<QuotePredictionData>();
            var ichi = AnalyzeForChart(candles);

            for(int i = 52; i < candles.Count - 5; i++)
            {
                var currentPrice = (float)candles[i].Close;
                var futurePrice = (float)candles[i + 5].Close;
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
