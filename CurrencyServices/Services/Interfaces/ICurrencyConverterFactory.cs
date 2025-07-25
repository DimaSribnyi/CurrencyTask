using CurrencyServices.Static;

namespace CurrencyServices.Services.Interfaces;

public interface ICurrencyConverterFactory
{
    ICurrencyConverterService Create(CurrencyProviderType provider);
}