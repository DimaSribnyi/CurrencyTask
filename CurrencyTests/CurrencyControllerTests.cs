using CurrencyAPI.Controllers;
using CurrencyServices.Models;
using CurrencyServices.Options;
using CurrencyServices.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;

public class CurrencyControllerTests
{
    private readonly Mock<ICurrencyService> _currencyServiceMock = new();
    private readonly CurrencyOptions _options = new()
    {
        BaseCurrency = "USD",
        RestrictedCurrencies = new() { "TRY", "PLN", "THB", "MXN" }
    };
    
    private readonly CurrencyController _controller;

    public CurrencyControllerTests()
    {
        var optionsMock = Options.Create(_options);
        _controller = new CurrencyController(_currencyServiceMock.Object, optionsMock);
    }

    [Fact]
    public async Task GetLatestRates_ReturnsRates_WhenBaseCurrencyProvided()
    {
        // Arrange
        var rates = new Dictionary<string, decimal> { ["EUR"] = 0.9m };
        _currencyServiceMock.Setup(s => s.GetLatestRatesAsync("EUR")).ReturnsAsync(rates);

        // Act
        var result = await _controller.GetLatestRates("EUR");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(rates, okResult.Value);
    }

    [Fact]
    public async Task GetLatestRates_UsesDefaultBaseCurrency_WhenNullProvided()
    {
        // Arrange
        var rates = new Dictionary<string, decimal> { ["EUR"] = 0.9m };
        _currencyServiceMock.Setup(s => s.GetLatestRatesAsync(_options.BaseCurrency)).ReturnsAsync(rates);

        // Act
        var result = await _controller.GetLatestRates(null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(rates, okResult.Value);
    }

    [Fact]
    public async Task Convert_ReturnsBadRequest_WhenFromCurrencyIsRestricted()
    {
        // Arrange
        var request = new CurrencyConversionRequest { From = "TRY", To = "USD", Amount = 10 };

        // Act
        var result = await _controller.Convert(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Contains("TRY", badRequestResult.Value.ToString());
    }

    [Fact]
    public async Task Convert_ReturnsBadRequest_WhenToCurrencyIsRestricted()
    {
        // Arrange
        var request = new CurrencyConversionRequest { From = "USD", To = "PLN", Amount = 10 };

        // Act
        var result = await _controller.Convert(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Contains("PLN", badRequestResult.Value.ToString());
    }

    [Fact]
    public async Task Convert_ReturnsConvertedAmount_WhenCurrenciesAllowed()
    {
        // Arrange
        var request = new CurrencyConversionRequest { From = "USD", To = "EUR", Amount = 10 };
        _currencyServiceMock.Setup(s => s.ConvertAsync(request)).ReturnsAsync(9m);

        // Act
        var result = await _controller.Convert(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(9m, okResult.Value);
    }

    [Fact]
    public async Task GetHistoricalRates_UsesDefaultBaseCurrency_WhenNull()
    {
        // Arrange
        var request = new HistoricalRatesRequest
        {
            BaseCurrency = null,
            StartDate = DateTime.Today.AddDays(-10),
            EndDate = DateTime.Today,
            Page = 1,
            PageSize = 10
        };
        var pagedResponse = new PaginatedResponse<HistoricalRate>
        {
            Items = new List<HistoricalRate>(),
            Page = 1,
            PageSize = 10,
            TotalCount = 0
        };
        _currencyServiceMock.Setup(s => s.GetHistoricalRatesAsync(It.Is<HistoricalRatesRequest>(r => r.BaseCurrency == _options.BaseCurrency)))
            .ReturnsAsync(pagedResponse);

        // Act
        var result = await _controller.GetHistoricalRates(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(pagedResponse, okResult.Value);
    }

    [Fact]
    public async Task GetHistoricalRates_ReturnsPagedResponse()
    {
        // Arrange
        var request = new HistoricalRatesRequest
        {
            BaseCurrency = "EUR",
            StartDate = DateTime.Today.AddDays(-10),
            EndDate = DateTime.Today,
            Page = 1,
            PageSize = 10
        };
        var pagedResponse = new PaginatedResponse<HistoricalRate>
        {
            Items = new List<HistoricalRate> { new HistoricalRate { Date = DateTime.Today, Rates = new Dictionary<string, decimal> { ["USD"] = 1.1m } } },
            Page = 1,
            PageSize = 10,
            TotalCount = 1
        };
        _currencyServiceMock.Setup(s => s.GetHistoricalRatesAsync(request)).ReturnsAsync(pagedResponse);

        // Act
        var result = await _controller.GetHistoricalRates(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(pagedResponse, okResult.Value);
    }
}
