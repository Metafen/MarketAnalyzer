using MarketAnalyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace MarketAnalyzer.Core.ML
{
    public class MLPredictor
    {
        private MLContext _mlContext;
        private ITransformer _model;

        public MLPredictor()
        {
            _mlContext = new MLContext(seed: 0);
        }

        public void TrainModel(List<QuotePredictionData> trainingData)
        {
            IDataView dataView = _mlContext.Data.LoadFromEnumerable(trainingData);

            var pipeline = _mlContext.Transforms.Concatenate("Features",
                nameof(QuotePredictionData.TenkanSen),
                nameof(QuotePredictionData.KijunSen),
                nameof(QuotePredictionData.SenkouSpanA),
                nameof(QuotePredictionData.SenkouSpanB),
                nameof(QuotePredictionData.RelativePricePosition))
                .Append(_mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(labelColumnName: "Label", maximumNumberOfIterations: 100));

            _model = pipeline.Fit(dataView);
        }

        public PredictionResult Predict(QuotePredictionData input)
        {
            if (_model == null)
            {
                System.Diagnostics.Debug.WriteLine("!!!! PRÓBA PREDYKCJI NA NIEWYTRENOWANYM MODELU !!!!");
                return null;
            }

            PredictionEngine<QuotePredictionData, QuotePredictionResponse> predictionEngine = 
                _mlContext.Model.CreatePredictionEngine<QuotePredictionData, QuotePredictionResponse>(_model);
            QuotePredictionResponse result = predictionEngine.Predict(input);

            double probability = 1.0 / (1.0 + Math.Exp(-result.Score));

            double finalConfidence = result.Prediction ? probability : (1.0 - probability);
            
            return new PredictionResult
            {
                IsUp = result.Prediction,
                Probability = (float)finalConfidence,
                RawProbability = (float)probability,
                Strength = finalConfidence > 0.75 ? "Silny" : (finalConfidence > 0.6 ? "Umiarkowany" : "Słaby"),
                ConfidenceColor = result.Prediction ? Colors.LimeGreen : Colors.OrangeRed
            };
        }

        public class QuotePredictionResponse
        {
            [ColumnName("PredictedLabel")]
            public bool Prediction { get; set; }
            public float Probability { get; set; }
            public float Score { get; set; }
        }
    }
}
