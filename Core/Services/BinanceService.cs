using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http.Json;
using MarketAnalyzer.Core.Models;
using MarketAnalyzer.Core.Helpers;

namespace MarketAnalyzer.Core.Services
{
    public class BinanceService
    {
        private readonly HttpClient _httpClient;

        public BinanceService(HttpClient http)
        {
            _httpClient = http;
        }
        public async Task<List<HistoricalQuote>> GetBinanceData(string symbol, string interval, int limit = 100, long? endTime = null)
        {
            var url = $"{Constants.KlinesEndpoint}?symbol={symbol}&interval={interval}&limit={limit}";
            if (endTime.HasValue) url += $"&endTime={endTime.Value}";

            var response = await _httpClient.GetFromJsonAsync<List<List<object>>>(url);
            var result = new List<HistoricalQuote>();

            if (response != null)
            {
                foreach (var item in response)
                {
                    var open = decimal.Parse(item[1].ToString(), System.Globalization.CultureInfo.InvariantCulture);
                    var close = decimal.Parse(item[4].ToString(), System.Globalization.CultureInfo.InvariantCulture);
                    
                    result.Add(new HistoricalQuote
                    {
                        Time = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(item[0].ToString())).DateTime,
                        Open = open,
                        High = decimal.Parse(item[2].ToString(), System.Globalization.CultureInfo.InvariantCulture),
                        Low = decimal.Parse(item[3].ToString(), System.Globalization.CultureInfo.InvariantCulture),
                        Close = close,
                        Volume = decimal.Parse(item[5].ToString(), System.Globalization.CultureInfo.InvariantCulture),
                        DidPriceGoUp = close > open
                    });
                }
            }
            return result;
        }
    }
}
