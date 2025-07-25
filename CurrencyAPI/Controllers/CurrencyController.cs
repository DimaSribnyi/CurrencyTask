using Asp.Versioning;
using CurrencyServices.Models;
using CurrencyServices.Options;
using CurrencyServices.Services.Interfaces;
using CurrencyServices.Static;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CurrencyAPI.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[ApiVersion("1.0")]
public class CurrencyController : ControllerBase
{
    private readonly HashSet<string> _restrictedCurrencies;
    private readonly ICurrencyService _currencyService;
    private readonly CurrencyOptions _options;

    public CurrencyController(ICurrencyService currencyService, IOptions<CurrencyOptions> options)
    {
        _currencyService = currencyService;
        _restrictedCurrencies =
            new HashSet<string>(options.Value.RestrictedCurrencies, StringComparer.OrdinalIgnoreCase);
        _options = options.Value;
    }

    [HttpGet]
    //[Authorize(Roles = AppConstants.AuthUserRole)] //need auth service
    public async Task<ActionResult<Dictionary<string, decimal>>> GetLatestRates([FromQuery] string? baseCurrency)
    {
        return Ok(await _currencyService.GetLatestRatesAsync(baseCurrency ?? _options.BaseCurrency));
    }

    [HttpGet("convert")]
    //[Authorize(Roles = AppConstants.AuthUserRole)] //need auth service
    public async Task<ActionResult<decimal>> Convert([FromQuery] CurrencyConversionRequest request)
    {
        if (_restrictedCurrencies.Contains(request.From) || _restrictedCurrencies.Contains(request.To))
            return BadRequest($"Currency {request.From} or {request.To} is not supported.");

        return Ok(await _currencyService.ConvertAsync(request));
    }

    [HttpGet("historical")]
    //[Authorize(Roles = AppConstants.AuthUserRole)] //need auth service
    public async Task<ActionResult<PaginatedResponse<HistoricalRate>>> GetHistoricalRates(
        [FromQuery] HistoricalRatesRequest request)
    {
        request.BaseCurrency ??= _options.BaseCurrency;
        return Ok(await _currencyService.GetHistoricalRatesAsync(request));
    }
}