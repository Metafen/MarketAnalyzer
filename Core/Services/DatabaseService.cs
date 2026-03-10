using MarketAnalyzer.Core.Models;
using SQLite;

namespace MarketAnalyzer.Core.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection _db;

        private async Task Init()
        {
            if (_db is not null) return;

            string dbPath = Path.Combine(FileSystem.AppDataDirectory, "MarketData.db3");
            _db = new SQLiteAsyncConnection(dbPath);

            await _db.CreateTableAsync<Models.HistoricalQuote>();
        }
        public async Task SaveQuotes(List<Models.HistoricalQuote> quotes)
        {
            await Init();

            foreach (var quote in quotes)
            {
                try
                {
                    HistoricalQuote existing = await _db.Table<HistoricalQuote>()
                        .Where(q => q.Time == quote.Time && q.Symbol == quote.Symbol && q.Interval == quote.Interval)
                        .FirstOrDefaultAsync();

                    if (existing != null)
                    {
                        await _db.DeleteAsync(existing);
                    }

                    await _db.InsertAsync(quote);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Błąd zapisu świecy: {ex.Message}");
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

        public async Task<List<HistoricalQuote>> GetLastQuotes(string symbol, string interval, int limit)
        {
            await Init();
            return await _db.Table<HistoricalQuote>()
                .Where(q => q.Symbol == symbol && q.Interval == interval)
                .OrderByDescending(q => q.Time)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<List<HistoricalQuote>> GetAllQuotes()
        {
            await Init();
            return await _db.Table<HistoricalQuote>().ToListAsync();
        }
    }
}
