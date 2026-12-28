using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class PaymentsController : ControllerBase
{
    private readonly IDealService _dealService;

    public PaymentsController(IDealService dealService)
    {
        _dealService = dealService;
    }

    /// <summary>
    /// Adds a buyer's payment and returns the deal with its new totals.
    /// </summary>
    /// <response code="201">Payment added</response>
    /// <response code="400">The amount is missing or a value is not valid</response>
    /// <response code="404">No deal with this ID</response>
    [HttpPost("deals/{dealId:guid}/payments")]
    [ProducesResponseType(typeof(DealResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DealResponse>> AddAsync(Guid dealId, PaymentRequest request, CancellationToken cancellationToken)
    {
        var deal = await _dealService.AddPaymentAsync(dealId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, deal);
    }

    /// <summary>
    /// Changes a payment and returns the deal with its new totals.
    /// </summary>
    /// <response code="200">Payment updated</response>
    /// <response code="400">The amount is missing or a value is not valid</response>
    /// <response code="404">No payment with this ID, or it is deleted</response>
    [HttpPut("payments/{id:guid}")]
    public async Task<ActionResult<DealResponse>> UpdateAsync(Guid id, PaymentRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _dealService.UpdatePaymentAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a payment (it is only marked deleted and can be brought back).
    /// </summary>
    /// <response code="204">Payment deleted</response>
    /// <response code="404">No payment with this ID, or it is already deleted</response>
    [HttpDelete("payments/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _dealService.DeletePaymentAsync(id, cancellationToken);
        return NoContent();
    }
}
