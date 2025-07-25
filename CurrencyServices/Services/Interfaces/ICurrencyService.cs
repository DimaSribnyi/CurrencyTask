using CurrencyServices.Models;

namespace CurrencyServices.Services.Interfaces;

public interface ICurrencyService
{
    Task<Dictionary<string, decimal>?> GetLatestRatesAsync(string baseCurrency);
    Task<decimal> ConvertAsync(CurrencyConversionRequest request);
    Task<PaginatedResponse<HistoricalRate>> GetHistoricalRatesAsync(HistoricalRatesRequest request);
}