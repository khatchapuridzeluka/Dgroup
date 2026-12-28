using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Route("exchange-rates")]
public class ExchangeRatesController : ControllerBase
{
    private readonly IExchangeRateService _rates;

    public ExchangeRatesController(IExchangeRateService rates)
    {
        _rates = rates;
    }

    /// <summary>
    /// Returns the newest official dollar rate of the National Bank.
    /// </summary>
    /// <response code="200">Rate retrieved successfully; empty until the first one was received</response>
    [HttpGet("latest")]
    public async Task<ActionResult<ExchangeRateResponse>> GetLatestAsync(CancellationToken cancellationToken)
    {
        return Ok(await _rates.GetLatestAsync(cancellationToken));
    }
}
