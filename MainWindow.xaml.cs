using System.Windows;
using System.Windows.Media;
using CurrencyConverter.Models;
using CurrencyConverter.Services;

namespace CurrencyConverter;

/// <summary>
/// Primary application window responsible for currency conversion UI.
/// Delegates rate loading to <see cref="ExchangeRateService"/>.
/// </summary>
public partial class MainWindow : Window
{
    private readonly ExchangeRateService _rateService = new();

    private Dictionary<string, decimal> _rates = [];
    private bool _isLoaded;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await InitializeRatesAsync();
    }

    /// <summary>
    /// Loads exchange rates on startup and updates the UI to reflect the rate source.
    /// </summary>
    private async Task InitializeRatesAsync()
    {
        ExchangeRateData data = await _rateService.LoadRatesAsync();
        _rates = data.Rates;

        var (statusText, statusColor) = data.Source switch
        {
            "live"   => ($"Live rates ({_rates.Count} currencies, updated: {data.LastUpdated})", "#A6E3A1"),
            "cached" => ($"Cached rates from {data.LastUpdated} (offline)", "#F9E2AF"),
            _        => ("Using built-in fallback rates (may be outdated)", "#F38BA8")
        };

        SetStatus(statusText, statusColor);
        PopulateCurrencies();
    }

    /// <summary>
    /// Updates the status indicator dot and label in the window header.
    /// </summary>
    private void SetStatus(string text, string hexColor)
    {
        StatusText.Text = text;
        StatusDot.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexColor));
    }

    /// <summary>
    /// Populates both currency combo boxes and sets sensible defaults (USD → EUR).
    /// </summary>
    private void PopulateCurrencies()
    {
        var currencies = _rates.Keys.OrderBy(k => k).ToList();
        FromCombo.ItemsSource = currencies;
        ToCombo.ItemsSource = currencies;

        FromCombo.SelectedItem = currencies.Contains("USD") ? "USD" : currencies.FirstOrDefault();
        ToCombo.SelectedItem = currencies.Contains("EUR") ? "EUR" : currencies.Skip(1).FirstOrDefault();

        _isLoaded = true;
        ConvertCurrency();
    }

    private void OnInputChanged(object sender, EventArgs e)
    {
        if (_isLoaded)
            ConvertCurrency();
    }

    private void OnSwapClicked(object sender, RoutedEventArgs e)
    {
        if (!_isLoaded) return;
        (FromCombo.SelectedItem, ToCombo.SelectedItem) = (ToCombo.SelectedItem, FromCombo.SelectedItem);
    }

    /// <summary>
    /// Resolves the effective currency code from a ComboBox, accounting for typed text.
    /// Returns null if the input does not match a known currency.
    /// </summary>
    private string? GetSelectedCurrency(System.Windows.Controls.ComboBox combo)
    {
        string? text = (combo.SelectedItem as string) ?? combo.Text?.Trim().ToUpperInvariant();
        if (text != null && _rates.ContainsKey(text))
            return text;
        return null;
    }

    /// <summary>
    /// Performs the conversion using the currently loaded rates.
    /// All rates are relative to USD, so conversion is: amount / sourceRate * targetRate.
    /// Displays a validation message when either currency code is unrecognized.
    /// </summary>
    private void ConvertCurrency()
    {
        string? from = GetSelectedCurrency(FromCombo);
        string? to = GetSelectedCurrency(ToCombo);

        if (from == null && to == null)
        {
            ResultText.Text = "Invalid source and target currency";
            return;
        }
        if (from == null)
        {
            ResultText.Text = "Invalid source currency";
            return;
        }
        if (to == null)
        {
            ResultText.Text = "Invalid target currency";
            return;
        }

        if (!decimal.TryParse(AmountBox.Text.Trim(), out decimal amount) || amount < 0)
        {
            ResultText.Text = "Enter a valid amount";
            return;
        }

        decimal result = amount / _rates[from] * _rates[to];
        ResultText.Text = $"{amount:N2} {from} = {result:N2} {to}";
    }
}
