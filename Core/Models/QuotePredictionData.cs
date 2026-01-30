using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketAnalyzer.Core.Models
{
    public class QuotePredictionData
    {
        public float TenkanSen { get; set; }
        public float KijunSen { get; set; }
        public float SenkouSpanA { get; set; }
        public float SenkouSpanB { get; set; }
        public float RelativePricePosition { get; set; }
        public float TenkanKijunCross { get; set; }
        public bool Label { get; set; }
    }
}
