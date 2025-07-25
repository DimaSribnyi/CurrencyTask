using CurrencyServices.Models;

namespace CurrencyServices.Services.Interfaces;

public interface ICurrencyConverterService
{
    Task<decimal> ConvertAsync(CurrencyConversionRequest request);
}