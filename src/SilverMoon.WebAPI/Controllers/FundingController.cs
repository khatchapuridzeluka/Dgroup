using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class FundingController : ControllerBase
{
    private readonly IFundingService _fundingService;

    public FundingController(IFundingService fundingService)
    {
        _fundingService = fundingService;
    }

    /// <summary>
    /// Returns the partners, banks and lenders with what each put in, got back and was paid in interest.
    /// </summary>
    /// <response code="200">Overview retrieved successfully</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/funding")]
    public async Task<ActionResult<FundingOverviewResponse>> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _fundingService.GetAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Returns the expected profit if everything free were sold, at the list prices or at the given price per square metre.
    /// </summary>
    /// <response code="200">Profit worked out</response>
    /// <response code="400">The price is negative</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/profit")]
    public async Task<ActionResult<ProfitResponse>> GetProfitAsync(
        Guid projectId, [FromQuery] decimal? pricePerM2, CancellationToken cancellationToken)
    {
        return Ok(await _fundingService.GetProfitAsync(projectId, pricePerM2, cancellationToken));
    }

    /// <summary>
    /// Adds a partner, a bank or a lender.
    /// </summary>
    /// <response code="201">Added</response>
    /// <response code="400">The name is missing or a value is not valid</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/funding-sources")]
    [ProducesResponseType(typeof(FundingSourceResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<FundingSourceResponse>> AddAsync(
        Guid projectId, FundingSourceRequest request, CancellationToken cancellationToken)
    {
        var added = await _fundingService.AddAsync(projectId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Changes a partner, bank or lender.
    /// </summary>
    /// <response code="200">Updated</response>
    /// <response code="400">The name is missing or a value is not valid</response>
    /// <response code="404">Nobody with this ID, or deleted</response>
    [HttpPut("funding-sources/{id:guid}")]
    public async Task<ActionResult<FundingSourceResponse>> UpdateAsync(
        Guid id, FundingSourceRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _fundingService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a partner, bank or lender with its entries (only marked deleted; it can be brought back).
    /// </summary>
    /// <response code="204">Deleted</response>
    /// <response code="404">Nobody with this ID, or already deleted</response>
    [HttpDelete("funding-sources/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _fundingService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Adds money put in, returned or paid as interest, and returns the partner, bank or lender with its new totals.
    /// </summary>
    /// <response code="201">Entry added</response>
    /// <response code="400">The amount is not above 0 or a value is not valid</response>
    /// <response code="404">Nobody with this ID</response>
    [HttpPost("funding-sources/{id:guid}/entries")]
    [ProducesResponseType(typeof(FundingSourceResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<FundingSourceResponse>> AddEntryAsync(
        Guid id, FundingEntryRequest request, CancellationToken cancellationToken)
    {
        var source = await _fundingService.AddEntryAsync(id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, source);
    }

    /// <summary>
    /// Changes an entry and returns the partner, bank or lender with its new totals.
    /// </summary>
    /// <response code="200">Entry updated</response>
    /// <response code="400">The amount is not above 0 or a value is not valid</response>
    /// <response code="404">No entry with this ID, or it is deleted</response>
    [HttpPut("funding-entries/{id:guid}")]
    public async Task<ActionResult<FundingSourceResponse>> UpdateEntryAsync(
        Guid id, FundingEntryRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _fundingService.UpdateEntryAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes an entry (it is only marked deleted and can be brought back).
    /// </summary>
    /// <response code="204">Entry deleted</response>
    /// <response code="404">No entry with this ID, or it is already deleted</response>
    [HttpDelete("funding-entries/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteEntryAsync(Guid id, CancellationToken cancellationToken)
    {
        await _fundingService.DeleteEntryAsync(id, cancellationToken);
        return NoContent();
    }
}
