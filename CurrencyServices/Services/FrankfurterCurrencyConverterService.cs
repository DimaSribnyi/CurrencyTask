using System.Text.Json;
using CurrencyServices.Options;
using CurrencyServices.Static;
using CurrencyServices.Models;
using CurrencyServices.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualBasic;

namespace CurrencyServices.Services;

public class FrankfurterCurrencyConverterService : ICurrencyConverterService
{
    private readonly IFrankfurterClient _frankfurterClient;
    private readonly IMemoryCache _cache;

    public FrankfurterCurrencyConverterService(IFrankfurterClient frankfurterClient, IMemoryCache memoryCache)
    {
        _frankfurterClient = frankfurterClient;
        _cache = memoryCache;
    }

    public async Task<decimal> ConvertAsync(CurrencyConversionRequest request)
    {
        var from = request.From.ToUpperInvariant();
        var to = request.To.ToUpperInvariant();

        if (from == to)
            return request.Amount;

        string cacheKey = $"Rate_{from}_{to}";

        if (_cache.TryGetValue(cacheKey, out decimal rate)) return Math.Round(request.Amount * rate, 2);
        
        var rates = await _frankfurterClient.GetConvertAsync(request);

        if (!rates.TryGetValue(to, out rate))
            throw new Exception($"Rate for {to} not found.");

        _cache.Set(cacheKey, rate, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
        });

        return Math.Round(request.Amount * rate, 2);
    }
}