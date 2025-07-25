using CurrencyServices.Models;

namespace CurrencyServices.Services.Interfaces;

public interface IFrankfurterClient
{
    Task<Dictionary<string, decimal>?> GetLatestRatesAsync(string baseCurrency);
    Task<Dictionary<string, decimal>> GetConvertAsync(CurrencyConversionRequest request);
    Task<List<HistoricalRate>?> GetHistoricalRatesAsync(HistoricalRatesRequest request);
}