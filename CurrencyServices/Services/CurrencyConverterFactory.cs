using System.Diagnostics.CodeAnalysis;
using CurrencyServices.Services.Interfaces;
using CurrencyServices.Static;
using Microsoft.Extensions.DependencyInjection;

namespace CurrencyServices.Services;

[ExcludeFromCodeCoverage]
public class CurrencyConverterFactory : ICurrencyConverterFactory
{
    private readonly IServiceProvider _serviceProvider;

    public CurrencyConverterFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public ICurrencyConverterService Create(CurrencyProviderType provider)
    {
        return provider switch
        {
            CurrencyProviderType.Frankfurter => _serviceProvider.GetRequiredService<FrankfurterCurrencyConverterService>(),
            _ => throw new NotImplementedException($"Provider {provider} not implemented.")
        };
    }
}