using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CurrencyServices.Models;
using CurrencyServices.Services;
using CurrencyServices.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Xunit;

public class FrankfurterCurrencyConverterServiceTests
{
    private readonly Mock<IFrankfurterClient> _mockClient;
    private readonly IMemoryCache _memoryCache;
    private readonly FrankfurterCurrencyConverterService _service;

    public FrankfurterCurrencyConverterServiceTests()
    {
        _mockClient = new Mock<IFrankfurterClient>();
        
        _memoryCache = new MemoryCache(new MemoryCacheOptions());

        _service = new FrankfurterCurrencyConverterService(_mockClient.Object, _memoryCache);
    }

    [Fact]
    public async Task ConvertAsync_ReturnsSameAmount_WhenFromEqualsTo()
    {
        // Arrange
        var request = new CurrencyConversionRequest
        {
            From = "USD",
            To = "USD",
            Amount = 100
        };

        // Act
        var result = await _service.ConvertAsync(request);

        // Assert
        Assert.Equal(100, result);
    }

    [Fact]
    public async Task ConvertAsync_UsesCache_WhenRateIsCached()
    {
        // Arrange
        var request = new CurrencyConversionRequest
        {
            From = "USD",
            To = "EUR",
            Amount = 200
        };

        string cacheKey = "Rate_USD_EUR";
        _memoryCache.Set(cacheKey, 0.85m);

        // Act
        var result = await _service.ConvertAsync(request);

        // Assert
        Assert.Equal(170, result);
        _mockClient.Verify(x => x.GetConvertAsync(It.IsAny<CurrencyConversionRequest>()), Times.Never);
    }

    [Fact]
    public async Task ConvertAsync_CallsClientAndCachesRate_WhenNotCached()
    {
        // Arrange
        var request = new CurrencyConversionRequest
        {
            From = "USD",
            To = "EUR",
            Amount = 100
        };

        _mockClient.Setup(x => x.GetConvertAsync(request)).ReturnsAsync(new Dictionary<string, decimal>
        {
            ["EUR"] = 0.9m
        });

        // Act
        var result = await _service.ConvertAsync(request);

        // Assert
        Assert.Equal(90, result);
        
        bool found = _memoryCache.TryGetValue("Rate_USD_EUR", out decimal cachedRate);
        Assert.True(found);
        Assert.Equal(0.9m, cachedRate);

        _mockClient.Verify(x => x.GetConvertAsync(request), Times.Once);
    }

    [Fact]
    public async Task ConvertAsync_ThrowsException_WhenRateNotFound()
    {
        // Arrange
        var request = new CurrencyConversionRequest
        {
            From = "USD",
            To = "UAH",
            Amount = 100
        };

        _mockClient.Setup(x => x.GetConvertAsync(request)).ReturnsAsync(new Dictionary<string, decimal>());

        // Act & Assert
        var ex = await Assert.ThrowsAsync<Exception>(() => _service.ConvertAsync(request));
        Assert.Equal("Rate for UAH not found.", ex.Message);
    }
}
