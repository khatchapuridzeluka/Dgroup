using BuildMore.Application.Contracts;
using BuildMore.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace BuildMore.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
[Route("expense-drafts/{id:guid}")]
public class ExpenseDraftsController : ControllerBase
{
    private readonly IExpenseDraftService _draftService;

    public ExpenseDraftsController(IExpenseDraftService draftService)
    {
        _draftService = draftService;
    }

    /// <summary>
    /// Saves an expense the assistant wrote down; agreeing again changes nothing.
    /// </summary>
    /// <response code="200">Saved as an expense with the draft's ID</response>
    /// <response code="400">The draft was changed after this version, is discarded, or is older than a day</response>
    /// <response code="404">No draft with this ID</response>
    [HttpPost("confirm")]
    public async Task<ActionResult<ExpenseDraftResponse>> ConfirmAsync(Guid id, ExpenseDraftRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _draftService.ConfirmAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Throws a draft away.
    /// </summary>
    /// <response code="200">Discarded</response>
    /// <response code="400">The draft is saved already</response>
    /// <response code="404">No draft with this ID</response>
    [HttpPost("discard")]
    public async Task<ActionResult<ExpenseDraftResponse>> DiscardAsync(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _draftService.DiscardAsync(id, cancellationToken));
    }

    /// <summary>
    /// Takes a saved draft back by deleting its expense, which the history can bring back.
    /// </summary>
    /// <response code="200">Expense deleted</response>
    /// <response code="400">The draft was never saved</response>
    /// <response code="404">No draft with this ID</response>
    [HttpPost("undo")]
    public async Task<ActionResult<ExpenseDraftResponse>> UndoAsync(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _draftService.UndoAsync(id, cancellationToken));
    }
}
