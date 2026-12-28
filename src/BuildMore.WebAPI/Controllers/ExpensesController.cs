using BuildMore.Application.Contracts;
using BuildMore.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace BuildMore.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpensesController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    /// <summary>
    /// Returns one page of the project's expenses, filtered and sorted, with the totals of everything that matches.
    /// </summary>
    /// <response code="200">Expenses retrieved successfully; empty when none matches</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/expenses")]
    public async Task<ActionResult<ExpenseListResponse>> GetAsync(
        Guid projectId, [FromQuery] ExpenseQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.GetAsync(projectId, query, cancellationToken));
    }

    /// <summary>
    /// Returns what the matching expenses add up to per month, category, supplier, name and kind; takes the filters of the list.
    /// </summary>
    /// <response code="200">Summary retrieved successfully; empty lists when nothing matches</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/expenses/summary")]
    public async Task<ActionResult<ExpenseSummaryResponse>> GetSummaryAsync(
        Guid projectId, [FromQuery] ExpenseQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.GetSummaryAsync(projectId, query, cancellationToken));
    }

    /// <summary>
    /// Returns the names, suppliers and payers used before, most used first, with the category each name was last saved with.
    /// </summary>
    /// <response code="200">Suggestions retrieved successfully</response>
    [HttpGet("projects/{projectId:guid}/expenses/suggestions")]
    public async Task<ActionResult<ExpenseSuggestionsResponse>> GetSuggestionsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.GetSuggestionsAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Returns the category a new expense with this name would get: the one the name had last, or the one its words point to.
    /// </summary>
    /// <response code="200">Category chosen</response>
    [HttpGet("projects/{projectId:guid}/expenses/category-guess")]
    public async Task<ActionResult<CategoryGuessResponse>> GuessCategoryAsync(
        Guid projectId, [FromQuery] string? name, [FromQuery] string? supplier, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.GuessCategoryAsync(projectId, name, supplier, cancellationToken));
    }

    /// <summary>
    /// Adds one expense.
    /// </summary>
    /// <response code="201">Expense added</response>
    /// <response code="400">The name or the amount is missing, or a value is not valid</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/expenses")]
    [ProducesResponseType(typeof(ExpenseResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ExpenseResponse>> AddAsync(Guid projectId, ExpenseRequest request, CancellationToken cancellationToken)
    {
        var added = await _expenseService.AddAsync(projectId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Reads rows copied from the workbook as expenses and marks the ones that look like money from a buyer; saves nothing.
    /// </summary>
    /// <response code="200">Rows read; empty when the text has none</response>
    /// <response code="400">The text is too long</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/expenses/paste")]
    public async Task<ActionResult<PastedExpensesResponse>> ReadPasteAsync(
        Guid projectId, PasteExpensesRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.ReadPasteAsync(projectId, request, cancellationToken));
    }

    /// <summary>
    /// Adds several expenses at once, all or none.
    /// </summary>
    /// <response code="200">Expenses added; returns how many</response>
    /// <response code="400">One of the expenses is not valid, or there are none or too many</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/expenses/add-many")]
    public async Task<ActionResult<ChangeSummary>> AddManyAsync(
        Guid projectId, AddExpensesRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.AddManyAsync(projectId, request, cancellationToken));
    }

    /// <summary>
    /// Changes one or more fields of several expenses at once.
    /// </summary>
    /// <response code="200">Expenses changed; returns how many</response>
    /// <response code="400">Nothing is selected, or a value is not valid</response>
    [HttpPost("projects/{projectId:guid}/expenses/change-many")]
    public async Task<ActionResult<ChangeSummary>> ChangeManyAsync(
        Guid projectId, ChangeExpensesRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.ChangeManyAsync(projectId, request, cancellationToken));
    }

    /// <summary>
    /// Deletes several expenses at once (they are only marked deleted and can be brought back).
    /// </summary>
    /// <response code="200">Expenses deleted; returns how many</response>
    /// <response code="400">Nothing is selected</response>
    [HttpPost("projects/{projectId:guid}/expenses/delete-many")]
    public async Task<ActionResult<ChangeSummary>> DeleteManyAsync(
        Guid projectId, ExpenseIdsRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.DeleteManyAsync(projectId, request, cancellationToken));
    }

    /// <summary>
    /// Changes an expense.
    /// </summary>
    /// <response code="200">Expense updated</response>
    /// <response code="400">The name or the amount is missing, or a value is not valid</response>
    /// <response code="404">No expense with this ID, or it is deleted</response>
    [HttpPut("expenses/{id:guid}")]
    public async Task<ActionResult<ExpenseResponse>> UpdateAsync(Guid id, ExpenseRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes an expense (it is only marked deleted and can be brought back).
    /// </summary>
    /// <response code="204">Expense deleted</response>
    /// <response code="404">No expense with this ID, or it is already deleted</response>
    [HttpDelete("expenses/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _expenseService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
