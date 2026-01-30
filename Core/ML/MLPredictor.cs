using MarketAnalyzer.Core.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace MarketAnalyzer.Core.ML
{
    internal class MLPredictor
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

        public bool Predict(QuotePredictionData input)
        {
            if (_model == null) return false;

            var predictionEngine = _mlContext.Model.CreatePredictionEngine<QuotePredictionData, QuotePredictionResponse>(_model);
            var result = predictionEngine.Predict(input);

            return result.Prediction;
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
