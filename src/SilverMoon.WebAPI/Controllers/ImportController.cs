using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.WebAPI.Requests;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Route("import")]
[Produces("application/json")]
public class ImportController : ControllerBase
{
    private const long MaxFileSize = 30 * 1024 * 1024;

    private readonly IImportService _importService;

    public ImportController(IImportService importService)
    {
        _importService = importService;
    }

    /// <summary>
    /// Reads the company's workbook and returns what would be imported, with the workbook's totals next to it; saves nothing.
    /// </summary>
    /// <response code="200">Workbook read</response>
    /// <response code="400">No file, not an .xlsx file, or a workbook without the sheets the import knows</response>
    [HttpPost("preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileSize)]
    public ActionResult<ImportPreviewResponse> Preview([FromForm] WorkbookUpload upload)
    {
        using var file = Open(upload.File);
        return Ok(_importService.Preview(file));
    }

    /// <summary>
    /// Imports the workbook as a new project; projects that exist already are not changed.
    /// </summary>
    /// <response code="201">Project imported</response>
    /// <response code="400">No file, not an .xlsx file, a workbook the import does not know, or no name or exchange rate</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileSize)]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProjectResponse>> ImportAsync([FromForm] WorkbookImport import, CancellationToken cancellationToken)
    {
        await using var file = Open(import.File);
        var request = new ImportRequest { Name = import.Name ?? "", UsdRate = import.UsdRate };
        var project = await _importService.ImportAsync(file, import.File!.FileName, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, project);
    }

    private static Stream Open(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            throw new InvalidRequestException(ErrorCode.FileMissing, "Choose an Excel file (.xlsx).");
        }

        return file.OpenReadStream();
    }
}
