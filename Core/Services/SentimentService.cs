using MarketAnalyzer.Core.Helpers;
using System.Text.Json;

namespace MarketAnalyzer.Core.Services
{
    public class SentimentService
    {
        private readonly HttpClient _http;
        public SentimentService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<(string Value, string Status)>> GetSentimentHistory()
        {
            string response = await _http.GetStringAsync(Constants.FearAndGreedUrl + "?limit=31");
            using JsonDocument doc = JsonDocument.Parse(response);

            List<(string Value, string Status)> history = new List<(string Value, string Status)>();
            JsonElement dataArray = doc.RootElement.GetProperty("data");

            foreach (JsonElement element in dataArray.EnumerateArray())
            {
                history.Add((
                    element.GetProperty("value").GetString() ?? "0",
                    element.GetProperty("value_classification").GetString() ?? "Neutral"
                ));
            }

            return history;
        }
    }
}
