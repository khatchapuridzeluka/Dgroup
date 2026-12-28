using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.Models;
using BuildMore.Application.Services;
using BuildMore.WebAPI.Requests;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace BuildMore.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class DocumentsController : ControllerBase
{
    private const long MaxRequestSize = DocumentService.MaxFileSize + (1024 * 1024);

    private readonly IDocumentService _documentService;

    public DocumentsController(IDocumentService documentService)
    {
        _documentService = documentService;
    }

    /// <summary>
    /// Returns the project's document groups in the order they were made, with how many documents each has.
    /// </summary>
    /// <response code="200">Groups retrieved successfully</response>
    [HttpGet("projects/{projectId:guid}/document-groups")]
    public async Task<ActionResult<IReadOnlyList<DocumentGroupResponse>>> GetGroupsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _documentService.GetGroupsAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Adds a document group after the existing ones.
    /// </summary>
    /// <response code="201">Group added</response>
    /// <response code="400">The name is empty, too long or already used</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/document-groups")]
    [ProducesResponseType(typeof(DocumentGroupResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DocumentGroupResponse>> AddGroupAsync(
        Guid projectId, DocumentGroupRequest request, CancellationToken cancellationToken)
    {
        var added = await _documentService.AddGroupAsync(projectId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Renames a document group.
    /// </summary>
    /// <response code="200">Group renamed</response>
    /// <response code="400">The name is empty, too long or already used</response>
    /// <response code="404">No group with this ID, or it is deleted</response>
    [HttpPut("document-groups/{id:guid}")]
    public async Task<ActionResult<DocumentGroupResponse>> RenameGroupAsync(
        Guid id, DocumentGroupRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _documentService.RenameGroupAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a document group together with its documents; bringing it back from the history brings them back too.
    /// </summary>
    /// <response code="204">Group deleted</response>
    /// <response code="404">No group with this ID, or it is already deleted</response>
    [HttpDelete("document-groups/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteGroupAsync(Guid id, CancellationToken cancellationToken)
    {
        await _documentService.DeleteGroupAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Returns the project's documents, newest first, optionally of one group or one unit, or matching words in their name.
    /// </summary>
    /// <response code="200">Documents retrieved successfully</response>
    [HttpGet("projects/{projectId:guid}/documents")]
    public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetAllAsync(
        Guid projectId, [FromQuery] Guid? groupId, [FromQuery] Guid? unitId, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        return Ok(await _documentService.GetAllAsync(projectId, groupId, unitId, search, cancellationToken));
    }

    /// <summary>
    /// Uploads one file into a group, optionally for a unit; at most 50 MB, and only kinds of files the app keeps.
    /// </summary>
    /// <response code="201">Document saved</response>
    /// <response code="400">No file, a file too large, or a kind of file that is not kept</response>
    /// <response code="404">No project, group or unit with this ID</response>
    [HttpPost("projects/{projectId:guid}/documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    [ProducesResponseType(typeof(DocumentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DocumentResponse>> UploadAsync(
        Guid projectId, [FromForm] DocumentFileUpload upload, CancellationToken cancellationToken)
    {
        if (upload.File is null || upload.File.Length == 0)
        {
            throw new InvalidRequestException(ErrorCode.FileMissing, "Choose a file.");
        }

        await using var content = upload.File.OpenReadStream();
        var saved = await _documentService.UploadAsync(
            projectId,
            new DocumentUpload
            {
                GroupId = upload.GroupId,
                UnitId = upload.UnitId,
                FileName = upload.File.FileName,
                Size = upload.File.Length,
                Content = content,
            },
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, saved);
    }

    /// <summary>
    /// Changes a document's name, its group, or the unit it belongs to.
    /// </summary>
    /// <response code="200">Document updated</response>
    /// <response code="400">The name is empty or too long</response>
    /// <response code="404">No document, group or unit with this ID</response>
    [HttpPut("documents/{id:guid}")]
    public async Task<ActionResult<DocumentResponse>> UpdateAsync(Guid id, DocumentRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _documentService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a document; it can be brought back from the history, its file stays kept.
    /// </summary>
    /// <response code="204">Document deleted</response>
    /// <response code="404">No document with this ID, or it is already deleted</response>
    [HttpDelete("documents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _documentService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Returns a document's file: PDFs, pictures and plain text open in the browser, other files and any with download are downloaded.
    /// </summary>
    /// <response code="200">The file</response>
    /// <response code="404">No document with this ID, or its file is missing</response>
    [HttpGet("documents/{id:guid}/file")]
    [Produces("application/octet-stream")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFileAsync(Guid id, [FromQuery] bool download, CancellationToken cancellationToken)
    {
        var file = await _documentService.GetFileAsync(id, cancellationToken);
        var disposition = new ContentDispositionHeaderValue(file.OpensInBrowser && !download ? "inline" : "attachment");
        disposition.SetHttpFileName(file.FileName);
        Response.Headers.ContentDisposition = disposition.ToString();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, max-age=86400";
        return File(file.Content, file.ContentType, enableRangeProcessing: true);
    }
}
