using SilverMoon.Application.WhatsApp;
using SilverMoon.WebAPI.Background;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Route("whatsapp/webhook")]
[AllowAnonymous]
public class WhatsAppController : ControllerBase
{
    private readonly WhatsAppSettings _settings;
    private readonly WhatsAppWebhook _webhook;
    private readonly WhatsAppQueue _queue;

    public WhatsAppController(WhatsAppSettings settings, WhatsAppWebhook webhook, WhatsAppQueue queue)
    {
        _settings = settings;
        _webhook = webhook;
        _queue = queue;
    }

    /// <summary>
    /// Answers Meta's check of the webhook address with the challenge, when the verify token matches.
    /// </summary>
    /// <response code="200">The challenge, as plain text</response>
    /// <response code="403">The verify token does not match</response>
    /// <response code="404">WhatsApp is not configured</response>
    [HttpGet]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode, [FromQuery(Name = "hub.verify_token")] string? token, [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (!_settings.IsConfigured)
        {
            return NotFound();
        }

        var answer = _webhook.Verify(mode, token, challenge);
        return answer is null ? Forbid() : Content(answer, "text/plain");
    }

    /// <summary>
    /// Takes the messages Meta sends, checks their signature and queues them to be answered.
    /// </summary>
    /// <response code="200">Taken; the answers follow on WhatsApp</response>
    /// <response code="401">The signature is missing or wrong</response>
    /// <response code="404">WhatsApp is not configured</response>
    [HttpPost]
    public async Task<IActionResult> ReceiveAsync()
    {
        if (!_settings.IsConfigured)
        {
            return NotFound();
        }

        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, HttpContext.RequestAborted);
        var body = buffer.ToArray();
        if (!_webhook.IsSigned(body, Request.Headers["X-Hub-Signature-256"].FirstOrDefault()))
        {
            return Unauthorized();
        }

        foreach (var message in _webhook.Read(body))
        {
            _queue.Add(message);
        }

        return Ok();
    }
}
