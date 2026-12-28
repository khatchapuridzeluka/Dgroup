using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Route("projects/{projectId:guid}/export")]
public class ExportController : ControllerBase
{
    private const string ExcelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IExportService _exportService;

    public ExportController(IExportService exportService)
    {
        _exportService = exportService;
    }

    /// <summary>
    /// Returns everything in the project as an Excel workbook: expenses, units, deals, payments, partners, budget and calculations.
    /// </summary>
    /// <response code="200">The .xlsx file</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, ExcelType)]
    public async Task<IActionResult> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Excel(await _exportService.ExportProjectAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Returns the expenses that match the filters as an Excel workbook; takes the same filters as the list.
    /// </summary>
    /// <response code="200">The .xlsx file</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("expenses")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, ExcelType)]
    public async Task<IActionResult> GetExpensesAsync(Guid projectId, [FromQuery] ExpenseQuery query, CancellationToken cancellationToken)
    {
        return Excel(await _exportService.ExportExpensesAsync(projectId, query, cancellationToken));
    }

    private FileContentResult Excel(ExportedFile file)
    {
        return File(file.Content, ExcelType, file.Name);
    }
}
