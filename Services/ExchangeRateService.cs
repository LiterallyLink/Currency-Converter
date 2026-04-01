using System.IO;
using System.Net.Http;
using System.Text.Json;
using CurrencyConverter.Models;

namespace CurrencyConverter.Services;

/// <summary>
/// Handles fetching, caching, and loading exchange rates using a tiered fallback strategy:
/// live API > local cache > hardcoded defaults.
/// </summary>
public class ExchangeRateService
{
    private const string ExchangeRateApiUrl = "https://open.er-api.com/v6/latest/USD";

    private static readonly string CacheFilePath =
        Path.Combine(AppContext.BaseDirectory, "rates_cache.json");

    /// <summary>
    /// Hardcoded fallback rates (USD base) used when both the API and cache are unavailable.
    /// </summary>
    private static readonly Dictionary<string, decimal> FallbackRates = new()
    {
        { "USD", 1.00m },
        { "EUR", 0.87m },
        { "GBP", 0.76m },
        { "JPY", 149.50m },
        { "CAD", 1.36m }
    };

    /// <summary>
    /// Loads exchange rates by attempting each source in order:
    /// 1. Fetch live rates from the ExchangeRate-API and persist them to a local cache.
    /// 2. If the API is unreachable, load previously cached rates from disk.
    /// 3. If no cache exists, return the hardcoded defaults defined above.
    /// </summary>
    public async Task<ExchangeRateData> LoadRatesAsync()
    {
        return await TryLoadLiveRatesAsync()
            ?? TryLoadCachedRates()
            ?? new ExchangeRateData
            {
                Source = "fallback",
                LastUpdated = "N/A",
                Rates = new Dictionary<string, decimal>(FallbackRates)
            };
    }

    /// <summary>
    /// Fetches live rates from the ExchangeRate-API and writes them to the local cache file.
    /// Returns null if the request fails or returns invalid data.
    /// </summary>
    private async Task<ExchangeRateData?> TryLoadLiveRatesAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            string json = await client.GetStringAsync(ExchangeRateApiUrl);
            var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.GetProperty("result").GetString() != "success")
                return null;

            var rates = ParseRates(root.GetProperty("rates"));
            if (rates.Count == 0)
                return null;

            string lastUpdated = root.GetProperty("time_last_update_utc").GetString() ?? "unknown";

            // Persist rates locally so they remain available when offline
            var cache = new { lastUpdated, rates };
            string cacheJson = JsonSerializer.Serialize(cache, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(CacheFilePath, cacheJson);

            return new ExchangeRateData
            {
                Source = "live",
                LastUpdated = lastUpdated,
                Rates = rates
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Loads previously cached rates from disk.
    /// Returns null if the cache file is missing, corrupted, or empty.
    /// </summary>
    private ExchangeRateData? TryLoadCachedRates()
    {
        if (!File.Exists(CacheFilePath))
            return null;

        try
        {
            string cacheJson = File.ReadAllText(CacheFilePath);
            var doc = JsonDocument.Parse(cacheJson);
            var root = doc.RootElement;

            string lastUpdated = root.GetProperty("lastUpdated").GetString() ?? "unknown";
            var rates = ParseRates(root.GetProperty("rates"));
            if (rates.Count == 0)
                return null;

            return new ExchangeRateData
            {
                Source = "cached",
                LastUpdated = lastUpdated,
                Rates = rates
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Deserializes a JSON object of currency code / rate pairs into a dictionary.
    /// Non-numeric entries are silently skipped.
    /// </summary>
    private static Dictionary<string, decimal> ParseRates(JsonElement ratesElement)
    {
        var rates = new Dictionary<string, decimal>();
        foreach (var prop in ratesElement.EnumerateObject())
        {
            if (prop.Value.TryGetDecimal(out decimal rate))
                rates[prop.Name] = rate;
        }
        return rates;
    }
}
