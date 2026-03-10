namespace MarketAnalyzer.Core.Models
{
    public class PredictionResult
    {
        public string StepName { get; set; } = string.Empty;
        public float Probability { get; set; }
        public float RawProbability { get; set; }
        public string Strength { get; set; }
        public bool IsUp { get; set; }

        public string PredictionText => Probability switch
        {
            >= 0.80f => "SILNE KUPUJ",
            >= 0.60f => "KUPUJ",
            <= 0.20f => "SILNE SPRZEDAJ",
            <= 0.40f => "SPRZEDAJ",
            _ => "NEUTRALNY"
        };

        public float Confidence => IsUp ? Probability : (1.0f - Probability);

        private Color _confidenceColor;
        public Color ConfidenceColor
        {
            get => _confidenceColor ?? (PredictionText.Contains("KUPUJ") ? Colors.LimeGreen : (PredictionText.Contains("SPRZEDAJ") ? Colors.Red : Colors.Gray));
            set => _confidenceColor = value;
        }

        public string ConfidenceText => $"Pewność: {Confidence:P0}";
    }
}
