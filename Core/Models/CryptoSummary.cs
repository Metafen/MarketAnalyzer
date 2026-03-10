using CommunityToolkit.Mvvm.ComponentModel;

namespace MarketAnalyzer.Core.Models
{
    public partial class CryptoSummary : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ChangeColor))]
        private double _percentChange;

        [ObservableProperty]
        private string _symbol;

        [ObservableProperty]
        private double _price;

        public Color ChangeColor => PercentChange >= 0 ? Colors.SpringGreen : Colors.OrangeRed;
        public string IconUrl => $"https://raw.githubusercontent.com/atomiclabs/cryptocurrency-icons/master/128/color/{Symbol.ToLower()}.png";
    }
}
