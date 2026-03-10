using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketAnalyzer.Core.Services
{
    public class StorageService
    {
        public async Task SaveSecureData(string key, string value)
        {
            await SecureStorage.Default.SetAsync(key, value);
        }
        public async Task<string> GetSecureData(string key)
        {
            return await SecureStorage.Default.GetAsync(key);
        }
        public void RemoveSecureData()
        {
            SecureStorage.Default.RemoveAll();
        }
    }
}