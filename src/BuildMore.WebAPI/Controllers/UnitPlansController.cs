using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces.Services;
using BuildMore.WebAPI.Requests;
using Microsoft.AspNetCore.Mvc;

namespace BuildMore.WebAPI.Controllers;

[ApiController]
[Route("units/{unitId:guid}/plan")]
[Produces("application/json")]
public class UnitPlansController : ControllerBase
{
    private const long MaxFileSize = 25 * 1024 * 1024;

    private readonly IUnitPlanService _unitPlanService;

    public UnitPlansController(IUnitPlanService unitPlanService)
    {
        _unitPlanService = unitPlanService;
    }

    /// <summary>
    /// Returns the unit's plan picture: the lighter copy for the page, or with original the file as it was uploaded.
    /// </summary>
    /// <response code="200">The picture</response>
    /// <response code="404">No unit with this ID, or the unit has no plan</response>
    [HttpGet]
    [Produces("image/webp", "image/png", "image/jpeg")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAsync(Guid unitId, [FromQuery] bool original, CancellationToken cancellationToken)
    {
        var plan = await _unitPlanService.GetAsync(unitId, original, cancellationToken);
        Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return File(plan.Content, plan.ContentType);
    }

    /// <summary>
    /// Uploads the unit's plan picture (PNG, JPEG or WebP), replacing the one it had.
    /// </summary>
    /// <response code="200">Plan saved; returns the unit</response>
    /// <response code="400">No file, or not a picture that can be read</response>
    /// <response code="404">No unit with this ID</response>
    [HttpPut]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<ActionResult<UnitResponse>> UploadAsync(Guid unitId, [FromForm] PlanUpload upload, CancellationToken cancellationToken)
    {
        if (upload.File is null || upload.File.Length == 0)
        {
            throw new InvalidRequestException(ErrorCode.FileMissing, "Choose a picture of the plan.");
        }

        using var copy = new MemoryStream();
        await upload.File.CopyToAsync(copy, cancellationToken);
        return Ok(await _unitPlanService.UploadAsync(unitId, copy.ToArray(), cancellationToken));
    }

    /// <summary>
    /// Removes the unit's plan picture.
    /// </summary>
    /// <response code="200">Plan removed; returns the unit</response>
    /// <response code="404">No unit with this ID</response>
    [HttpDelete]
    public async Task<ActionResult<UnitResponse>> DeleteAsync(Guid unitId, CancellationToken cancellationToken)
    {
        return Ok(await _unitPlanService.DeleteAsync(unitId, cancellationToken));
    }
}
