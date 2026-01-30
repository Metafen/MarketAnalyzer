using SQLite;

namespace MarketAnalyzer.Core.Models
{
    public class HistoricalQuote
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public DateTime Time { get; set; }
        public decimal Open { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Close { get; set; }
        public decimal Volume { get; set; }
        public bool DidPriceGoUp { get; set; }
        [Indexed]
        public string Symbol { get; set; }
        [Indexed]
        public string Interval { get; set; }
    }
}
