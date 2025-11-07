using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketAnalyzer.Core.Models
{
    internal class IchimokuResult
    {
        public double Tenkan { get; set; }
        public double Kijun { get; set; }
        public double SenkouSpanA { get; set; }
        public double SenkouSpanB { get; set; }
        public double ChikouSpan { get; set; }
        public string Trend = "String"; //{ get; set; }
    }
}
