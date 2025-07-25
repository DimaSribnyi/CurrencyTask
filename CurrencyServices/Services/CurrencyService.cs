using CurrencyServices.Models;
using CurrencyServices.Services.Interfaces;
using CurrencyServices.Static;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace CurrencyServices.Services;

public class CurrencyService : ICurrencyService
{
    private readonly IFrankfurterClient _client;
    private readonly ICurrencyConverterFactory _factory;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(30);

    private string _cacheKey = "LatestRates_{curr}";

    public CurrencyService(IFrankfurterClient client, ICurrencyConverterFactory factory, IMemoryCache cache)
    {
        _client = client;
        _factory = factory;
        _cache = cache;
    }

    public async Task<Dictionary<string, decimal>?> GetLatestRatesAsync(string baseCurrency)
    {
        string cacheKey = $"LatestRates_{baseCurrency.ToUpperInvariant()}";

        if (_cache.TryGetValue(cacheKey, out Dictionary<string, decimal>? rates)) return rates;
        
        rates = await _client.GetLatestRatesAsync(baseCurrency);

        var cacheEntryOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(_cacheDuration);

        _cache.Set(cacheKey, rates, cacheEntryOptions);

        return rates;
    }

    public async Task<decimal> ConvertAsync(CurrencyConversionRequest request)
    {
        ICurrencyConverterService service = _factory.Create(CurrencyProviderType.Frankfurter);
        return await service.ConvertAsync(request);
    }

    public async Task<PaginatedResponse<HistoricalRate>> GetHistoricalRatesAsync(HistoricalRatesRequest request)
    {
        string cacheKey = $"HistoricalRates_{request.BaseCurrency!.ToUpperInvariant()}_{request.StartDate:yyyyMMdd}_{request.EndDate:yyyyMMdd}";

        if (!_cache.TryGetValue(cacheKey, out List<HistoricalRate>? allRates))
        {
            allRates = await _client.GetHistoricalRatesAsync(request) ?? [];

            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration);

            _cache.Set(cacheKey, allRates, cacheEntryOptions);
        }

        var paged = allRates!
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return new PaginatedResponse<HistoricalRate>
        {
            Items = paged,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = allRates!.Count
        };
    }
}