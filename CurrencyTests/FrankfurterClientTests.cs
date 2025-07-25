using System.Net;
using System.Net.Http;
using System.Text.Json;
using CurrencyServices.Models;
using CurrencyServices.Services;
using CurrencyServices.Services.Interfaces;
using CurrencyServices.Static;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Xunit;

public class FrankfurterClientTests
{
    private HttpClient CreateMockHttpClient(HttpResponseMessage response)
    {
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        handlerMock
           .Protected()
           .Setup<Task<HttpResponseMessage>>(
              "SendAsync",
              ItExpr.IsAny<HttpRequestMessage>(),
              ItExpr.IsAny<CancellationToken>()
           )
           .ReturnsAsync(response)
           .Verifiable();

        return new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("https://api.frankfurter.app")
        };
    }

    private IFrankfurterClient CreateClient(HttpClient httpClient)
    {
        var factoryMock = new Mock<IHttpClientFactory>();
        factoryMock.Setup(f => f.CreateClient(AppConstants.FrankfurtHttpClient)).Returns(httpClient);

        var logger = new LoggerFactory().CreateLogger<FrankfurterClient>();
        return new FrankfurterClient(factoryMock.Object, logger);
    }

    [Fact]
    public async Task GetLatestRatesAsync_ReturnsRates()
    {
        // Arrange
        var expectedRates = new Dictionary<string, decimal>
        {
            { "USD", 1.2m },
            { "GBP", 0.85m }
        };

        var json = JsonSerializer.Serialize(new
        {
            amount = 1,
            baseCurrency = "EUR",
            date = "2023-01-01",
            rates = expectedRates
        });

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        };

        var httpClient = CreateMockHttpClient(response);
        var client = CreateClient(httpClient);

        // Act
        var result = await client.GetLatestRatesAsync("EUR");

        // Assert
        Assert.Equal(expectedRates, result);
    }

    [Fact]
    public async Task GetConvertAsync_ReturnsConvertedRate()
    {
        // Arrange
        var request = new CurrencyConversionRequest
        {
            From = "EUR",
            To = "USD",
            Amount = 100
        };

        var json = JsonSerializer.Serialize(new
        {
            amount = 1,
            baseCurrency = "EUR",
            date = "2023-01-01",
            rates = new Dictionary<string, decimal> { { "USD", 1.1m } }
        });

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        };

        var httpClient = CreateMockHttpClient(response);
        var client = CreateClient(httpClient);

        // Act
        var result = await client.GetConvertAsync(request);

        // Assert
        Assert.Single(result);
        Assert.Equal(1.1m, result["USD"]);
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_ReturnsSortedRates()
    {
        // Arrange
        var request = new HistoricalRatesRequest
        {
            StartDate = new DateTime(2024, 01, 01),
            EndDate = new DateTime(2024, 01, 03),
            BaseCurrency = "EUR"
        };

        var json = JsonSerializer.Serialize(new
        {
            amount = 1,
            baseCurrency = "EUR",
            rates = new Dictionary<string, Dictionary<string, decimal>>
            {
                { "2024-01-03", new() { { "USD", 1.2m } } },
                { "2024-01-01", new() { { "USD", 1.1m } } },
                { "2024-01-02", new() { { "USD", 1.15m } } }
            }
        });

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        };

        var httpClient = CreateMockHttpClient(response);
        var client = CreateClient(httpClient);

        // Act
        var result = await client.GetHistoricalRatesAsync(request);

        // Assert
        Assert.Equal(3, result?.Count);
        Assert.Equal(new DateTime(2024, 01, 01), result![0].Date);
        Assert.Equal(new DateTime(2024, 01, 02), result[1].Date);
        Assert.Equal(new DateTime(2024, 01, 03), result[2].Date);
    }
}
