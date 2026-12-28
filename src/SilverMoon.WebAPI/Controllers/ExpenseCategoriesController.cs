using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class ExpenseCategoriesController : ControllerBase
{
    private readonly IExpenseCategoryService _categoryService;

    public ExpenseCategoriesController(IExpenseCategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>
    /// Returns the project's expense categories in order, with how many expenses each has.
    /// </summary>
    /// <response code="200">Categories retrieved successfully</response>
    [HttpGet("projects/{projectId:guid}/expense-categories")]
    public async Task<ActionResult<IReadOnlyList<ExpenseCategoryResponse>>> GetAllAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _categoryService.GetAllAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Adds an expense category after the existing ones.
    /// </summary>
    /// <response code="201">Category added</response>
    /// <response code="400">The name is empty, too long or already used</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/expense-categories")]
    [ProducesResponseType(typeof(ExpenseCategoryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ExpenseCategoryResponse>> AddAsync(
        Guid projectId, ExpenseCategoryRequest request, CancellationToken cancellationToken)
    {
        var added = await _categoryService.AddAsync(projectId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Changes a category's name, colour or kind; its expenses follow.
    /// </summary>
    /// <response code="200">Category updated</response>
    /// <response code="400">The name is empty, too long or already used</response>
    /// <response code="404">No category with this ID, or it is deleted</response>
    [HttpPut("expense-categories/{id:guid}")]
    public async Task<ActionResult<ExpenseCategoryResponse>> UpdateAsync(
        Guid id, ExpenseCategoryRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _categoryService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a category and moves its expenses to another one.
    /// </summary>
    /// <response code="204">Category deleted</response>
    /// <response code="400">It has expenses and no category to move them to was given, or it is the last one</response>
    /// <response code="404">No category with this ID, or it is already deleted</response>
    [HttpDelete("expense-categories/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, [FromQuery] Guid? moveTo, CancellationToken cancellationToken)
    {
        await _categoryService.DeleteAsync(id, moveTo, cancellationToken);
        return NoContent();
    }
}
