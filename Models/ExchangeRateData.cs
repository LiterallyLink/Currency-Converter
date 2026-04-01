namespace CurrencyConverter.Models;

/// <summary>
/// Represents a set of exchange rates relative to a base currency (USD).
/// </summary>
public class ExchangeRateData
{
    /// <summary>
    /// Describes where the rates were sourced from: "live", "cached", or "fallback".
    /// </summary>
    public required string Source { get; init; }

    /// <summary>
    /// Human-readable timestamp of when the rates were last updated.
    /// </summary>
    public required string LastUpdated { get; init; }

    /// <summary>
    /// Currency code to exchange rate mappings (e.g. "EUR" → 0.87m).
    /// All rates are relative to USD as the base currency.
    /// </summary>
    public required Dictionary<string, decimal> Rates { get; init; }
}
