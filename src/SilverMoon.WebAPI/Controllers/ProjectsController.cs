using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Route("projects")]
[Produces("application/json")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    /// <summary>
    /// Returns every project (building), oldest first.
    /// </summary>
    /// <response code="200">Projects retrieved successfully; empty before the first one</response>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAllAsync(CancellationToken cancellationToken)
    {
        return Ok(await _projectService.GetAllAsync(cancellationToken));
    }

    /// <summary>
    /// Adds an empty project with the usual expense categories.
    /// </summary>
    /// <response code="201">Project added</response>
    /// <response code="400">The name is empty, a text is too long or the exchange rate is not valid</response>
    [HttpPost]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProjectResponse>> AddAsync(ProjectRequest request, CancellationToken cancellationToken)
    {
        var added = await _projectService.AddAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Changes a project's details, its exchange rate and its bank target; every total follows the new rate at once.
    /// </summary>
    /// <response code="200">Project updated</response>
    /// <response code="400">The name is empty, a text is too long or the exchange rate is not valid</response>
    /// <response code="404">No project with this ID, or it is deleted</response>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectResponse>> UpdateAsync(Guid id, ProjectRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _projectService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a project (it is only marked deleted and can be brought back with everything in it).
    /// </summary>
    /// <response code="204">Project deleted</response>
    /// <response code="404">No project with this ID, or it is already deleted</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _projectService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
