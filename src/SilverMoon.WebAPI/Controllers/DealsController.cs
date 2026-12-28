using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class DealsController : ControllerBase
{
    private readonly IDealService _dealService;

    public DealsController(IDealService dealService)
    {
        _dealService = dealService;
    }

    /// <summary>
    /// Returns the project's sales, reservations and barters with their payments, what is paid and left, and the totals.
    /// </summary>
    /// <response code="200">Deals retrieved successfully</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/deals")]
    public async Task<ActionResult<DealListResponse>> GetAllAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _dealService.GetAllAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Returns how the buyers pay: money received per month, how far the sales are paid, and mortgages and registrations apart.
    /// </summary>
    /// <response code="200">Analytics retrieved successfully; empty lists when nothing is sold</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/deals/analytics")]
    public async Task<ActionResult<DealAnalyticsResponse>> GetAnalyticsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _dealService.GetAnalyticsAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Sells, reserves or barters a free unit, with a first payment when there is one.
    /// </summary>
    /// <response code="201">Deal added</response>
    /// <response code="400">The unit already has a deal, the buyer or the price is missing, or a value is not valid</response>
    /// <response code="404">No unit with this ID</response>
    [HttpPost("units/{unitId:guid}/deals")]
    [ProducesResponseType(typeof(DealResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DealResponse>> AddAsync(Guid unitId, DealRequest request, CancellationToken cancellationToken)
    {
        var added = await _dealService.AddAsync(unitId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Changes a deal's buyer, price and other details.
    /// </summary>
    /// <response code="200">Deal updated</response>
    /// <response code="400">The buyer or the price is missing, or a value is not valid</response>
    /// <response code="404">No deal with this ID, or it is deleted</response>
    [HttpPut("deals/{id:guid}")]
    public async Task<ActionResult<DealResponse>> UpdateAsync(Guid id, DealRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _dealService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Changes a deal's bank, utility and VAT figures.
    /// </summary>
    /// <response code="200">Figures updated</response>
    /// <response code="400">A figure is negative or a text is too long</response>
    /// <response code="404">No deal with this ID, or it is deleted</response>
    [HttpPut("deals/{id:guid}/accounting")]
    public async Task<ActionResult<DealResponse>> UpdateAccountingAsync(
        Guid id, DealAccountingRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _dealService.UpdateAccountingAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a deal with its payments; the unit is free again (it is only marked deleted and can be brought back).
    /// </summary>
    /// <response code="204">Deal deleted</response>
    /// <response code="404">No deal with this ID, or it is already deleted</response>
    [HttpDelete("deals/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _dealService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
