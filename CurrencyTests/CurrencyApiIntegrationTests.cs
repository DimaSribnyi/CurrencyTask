using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CurrencyTests;

public class CurrencyApiIntegrationTests : IClassFixture<CurrencyApiFactory>
{
    private readonly HttpClient _client;

    public CurrencyApiIntegrationTests(CurrencyApiFactory factory)
    {
        _client = factory.CreateClient();
        
        var config = factory.Services.GetRequiredService<IConfiguration>();
        
        var key = config["JwtAuthOptions:Key"];
        var issuer = config["JwtAuthOptions:Issuer"];
        var audience = config["JwtAuthOptions:Audience"];

        var jwtToken = JwtTokenHelper.GenerateJwtToken(key, issuer, audience, new[]
        {
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.Role, "user")
        });
        
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);
    }

    [Fact]
    public async Task GetLatestRates_ReturnsSuccess()
    {
        var response = await _client.GetAsync("/api/v1/Currency?baseCurrency=USD");
        response.EnsureSuccessStatusCode();
        var rates = await response.Content.ReadFromJsonAsync<Dictionary<string, decimal>>();

        Assert.NotNull(rates);
        Assert.True(rates.Count > 0);
    }
}