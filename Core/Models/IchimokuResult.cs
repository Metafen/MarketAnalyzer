namespace MarketAnalyzer.Core.Models
{
    public class IchimokuResult
    {
        public List<double?> TenkanSen { get; set; } = new();
        public List<double?> KijunSen { get; set; } = new();
        public List<double?> SenkouSpanA { get; set; } = new();
        public List<double?> SenkouSpanB { get; set; } = new();
        public string OverallTrend { get; set; } = "Neutralny";
    }
}
