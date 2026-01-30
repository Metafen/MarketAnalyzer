using MarketAnalyzer.Core.Models;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketAnalyzer.Core.Services
{
    class DatabaseService
    {
        private SQLiteAsyncConnection _db;

        async Task Init()
        {
            if (_db is not null) return;

            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "MarketData.db3");
            _db = new SQLiteAsyncConnection(dbPath);

            await _db.CreateTableAsync<Models.HistoricalQuote>();
        }
        public async Task SaveQuotes(List<Models.HistoricalQuote> quotes)
        {
            await Init();

            foreach (var quote in quotes)
            {
                var existing = await _db.Table<Models.HistoricalQuote>()
                    .Where(q => q.Time == quote.Time && q.Symbol == quote.Symbol && q.Interval == quote.Interval)
                    .FirstOrDefaultAsync();
                if (existing is null)
                {
                    await _db.InsertAllAsync(quotes);
                }
            }
        }
        public async Task ClearAllQuotes()
        {
            await Init();
            await _db.DropTableAsync<HistoricalQuote>();
            await _db.CreateTableAsync<HistoricalQuote>();
        }

        public async Task<int> GetQuotesCount()
        {
            await Init();
            return await _db.Table<HistoricalQuote>().CountAsync();
        }

        public async Task<List<HistoricalQuote>> GetQuotes(string symbol, string interval)
        {
            await Init();
            return await _db.Table<HistoricalQuote>()
                .Where(q => q.Symbol == symbol && q.Interval == interval)
                .OrderBy(q => q.Time)
                .ToListAsync();
        }
    }
}
