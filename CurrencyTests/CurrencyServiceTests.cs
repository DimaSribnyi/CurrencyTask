using CurrencyServices.Models;
using CurrencyServices.Services;
using CurrencyServices.Services.Interfaces;
using CurrencyServices.Static;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Xunit;

public class CurrencyServiceTests
{
    private readonly Mock<IFrankfurterClient> _clientMock;
    private readonly Mock<ICurrencyConverterFactory> _factoryMock;
    private readonly Mock<ICurrencyConverterService> _converterMock;
    private readonly IMemoryCache _cache;
    private readonly CurrencyService _currencyService;

    public CurrencyServiceTests()
    {
        _clientMock = new Mock<IFrankfurterClient>();
        _factoryMock = new Mock<ICurrencyConverterFactory>();
        _converterMock = new Mock<ICurrencyConverterService>();
        _cache = new MemoryCache(new MemoryCacheOptions());
        _currencyService = new CurrencyService(_clientMock.Object, _factoryMock.Object, _cache);
    }

    [Fact]
    public async Task GetLatestRatesAsync_ReturnsRates_AndCachesThem()
    {
        // Arrange
        string baseCurrency = "USD";
        var expectedRates = new Dictionary<string, decimal> { { "EUR", 0.85m } };
        _clientMock.Setup(x => x.GetLatestRatesAsync(baseCurrency))
                   .ReturnsAsync(expectedRates);

        // Act
        var result1 = await _currencyService.GetLatestRatesAsync(baseCurrency);
        var result2 = await _currencyService.GetLatestRatesAsync(baseCurrency); // From cache

        // Assert
        Assert.Equal(expectedRates, result1);
        Assert.Equal(expectedRates, result2);
        _clientMock.Verify(x => x.GetLatestRatesAsync(baseCurrency), Times.Once); // cached second time
    }

    [Fact]
    public async Task ConvertAsync_UsesCorrectService()
    {
        // Arrange
        var request = new CurrencyConversionRequest
        {
            From = "USD",
            To = "EUR",
            Amount = 100
        };

        decimal expected = 85;
        _factoryMock.Setup(f => f.Create(CurrencyProviderType.Frankfurter))
                    .Returns(_converterMock.Object);

        _converterMock.Setup(c => c.ConvertAsync(request))
                      .ReturnsAsync(expected);

        var service = new CurrencyService(_clientMock.Object, _factoryMock.Object, _cache);

        // Act
        var result = await service.ConvertAsync(request);

        // Assert
        Assert.Equal(expected, result);
        _factoryMock.Verify(f => f.Create(CurrencyProviderType.Frankfurter), Times.Once);
        _converterMock.Verify(c => c.ConvertAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_ReturnsPagedResponse_AndCachesIt()
    {
        // Arrange
        var request = new HistoricalRatesRequest
        {
            BaseCurrency = "USD",
            StartDate = new DateTime(2023, 1, 1),
            EndDate = new DateTime(2023, 1, 5),
            Page = 1,
            PageSize = 2
        };

        var allRates = new List<HistoricalRate>
        {
            new() { Date = new DateTime(2023, 1, 1), Rates = new Dictionary<string, decimal> { { "EUR", 0.85m } } },
            new() { Date = new DateTime(2023, 1, 2), Rates = new Dictionary<string, decimal> { { "EUR", 0.86m } } },
            new() { Date = new DateTime(2023, 1, 3), Rates = new Dictionary<string, decimal> { { "EUR", 0.87m } } },
        };

        _clientMock.Setup(c => c.GetHistoricalRatesAsync(request))
                   .ReturnsAsync(allRates);

        // Act
        var result1 = await _currencyService.GetHistoricalRatesAsync(request);
        var result2 = await _currencyService.GetHistoricalRatesAsync(request); // cached

        // Assert
        Assert.Equal(2, result1.Items.Count);
        Assert.Equal(3, result1.TotalCount);
        Assert.Equal(new DateTime(2023, 1, 1), result1.Items[0].Date);
        Assert.Equal(new DateTime(2023, 1, 2), result1.Items[1].Date);

        Assert.Equal(result1.TotalCount, result2.TotalCount);
        _clientMock.Verify(c => c.GetHistoricalRatesAsync(request), Times.Once);
    }
}
