using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
[Route("projects/{projectId:guid}/chats")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Returns a conversation with the assistant.
    /// </summary>
    /// <response code="200">Conversation retrieved successfully</response>
    /// <response code="404">No conversation with this ID in the project</response>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ChatResponse>> GetAsync(Guid projectId, Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _chatService.GetAsync(projectId, id, cancellationToken));
    }

    /// <summary>
    /// Asks the assistant and returns the conversation with its answer; a paid call of the language model.
    /// </summary>
    /// <response code="200">Answered</response>
    /// <response code="400">The question is empty or too long</response>
    /// <response code="404">No project or conversation with this ID</response>
    /// <response code="503">No answer: no API key, today's limit is reached, or the model cannot be reached</response>
    [HttpPost]
    public async Task<ActionResult<ChatResponse>> AskAsync(Guid projectId, AskRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _chatService.AskAsync(projectId, request, cancellationToken));
    }
}
