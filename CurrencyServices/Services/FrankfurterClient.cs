using System.Text.Json;
using CurrencyServices.Options;
using CurrencyServices.Models;
using CurrencyServices.Services.Interfaces;
using CurrencyServices.Static;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CurrencyServices.Services;

public class FrankfurterClient : IFrankfurterClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FrankfurterClient> _logger;
    
    public FrankfurterClient(IHttpClientFactory factory, ILogger<FrankfurterClient> logger)
    {
        _logger = logger;
        _httpClient = factory.CreateClient(AppConstants.FrankfurtHttpClient);
    }

    public async Task<Dictionary<string, decimal>?> GetLatestRatesAsync(string baseCurrency)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/latest?base={baseCurrency.Trim()}");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var parsed = JsonSerializer.Deserialize<FrankfurterResponse>(content);

            return parsed?.Rates ?? new Dictionary<string, decimal>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GET request to /latest failed with base currency: {curr}", baseCurrency);
            throw;
        }
    }

    public async Task<Dictionary<string, decimal>> GetConvertAsync(CurrencyConversionRequest request)
    {
        var url = $"/latest?base={request.From.ToLowerInvariant().Trim()}&symbols={request.To.ToLowerInvariant().Trim()}";
        try
        {
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("rates", out var rates)) return new Dictionary<string, decimal>();
            
            var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in rates.EnumerateObject())
            {
                if (prop.Value.TryGetDecimal(out var rate))
                    result[prop.Name] = rate;
            }
            return result;

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GET request to /latest failed with Amount: {amount}, from: {from}. to {to}", request.Amount, request.From, request.To);
            throw;
        }
    }

    public async Task<List<HistoricalRate>?> GetHistoricalRatesAsync(HistoricalRatesRequest request)
    {
        string from = request.StartDate.ToString("yyyy-MM-dd");
        string to = request.EndDate.ToString("yyyy-MM-dd");
        string baseCurrency = request.BaseCurrency!;

        try
        {
            var response = await _httpClient.GetAsync($"/{from}..{to}?from={baseCurrency}");
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            var parsed = JsonSerializer.Deserialize<FrankfurterHistoricalResponse>(content);

            var result = parsed?.Rates
                .Select(kvp => new HistoricalRate
                {
                    Date = DateTime.Parse(kvp.Key),
                    Rates = kvp.Value
                })
                .OrderBy(r => r.Date)
                .ToList() ?? [];

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GET request to /latest failed with Base currency: {baseCurrency}, from: {from}. to {to}", baseCurrency, from, to);
            throw;
        }
    }
}