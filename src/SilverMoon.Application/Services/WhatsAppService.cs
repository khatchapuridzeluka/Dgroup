using System.Text;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Application.WhatsApp;
using SilverMoon.Domain.Chat;

namespace SilverMoon.Application.Services;

public class WhatsAppService : IWhatsAppService
{
    internal const int MaxMessageLength = 4_000;

    private static readonly Dictionary<string, string> PagePaths = new()
    {
        ["overview"] = "",
        ["expenses"] = "expenses",
        ["units"] = "units",
        ["sales"] = "sales",
        ["partners"] = "partners",
        ["budget"] = "budget",
    };

    private readonly WhatsAppSettings _settings;
    private readonly IChatService _chat;
    private readonly IProjectStore _projects;
    private readonly IWhatsAppSender _sender;
    private readonly ISpeechToText _speech;

    public WhatsAppService(WhatsAppSettings settings, IChatService chat, IProjectStore projects, IWhatsAppSender sender, ISpeechToText speech)
    {
        _settings = settings;
        _chat = chat;
        _projects = projects;
        _sender = sender;
        _speech = speech;
    }

    public async Task<bool> HandleAsync(WhatsAppMessage message, CancellationToken cancellationToken = default)
    {
        if (_settings.Find(message.From) is not { } contact)
        {
            return false;
        }

        if (message.Type == "audio")
        {
            return await AnswerVoiceAsync(message, contact, cancellationToken);
        }

        if (message.Type != "text" || string.IsNullOrWhiteSpace(message.Text))
        {
            await _sender.SendTextAsync(message.From, WhatsAppText.OnlyText, cancellationToken);
            return true;
        }

        return await AnswerAsync(message, contact, message.Text.Trim(), typingShown: false, cancellationToken);
    }

    private async Task<bool> AnswerVoiceAsync(WhatsAppMessage message, WhatsAppContact contact, CancellationToken cancellationToken)
    {
        if (!_speech.IsConfigured || message.AudioId is null)
        {
            await _sender.SendTextAsync(message.From, WhatsAppText.VoiceOff, cancellationToken);
            return true;
        }

        await _sender.ShowTypingAsync(message.Id, cancellationToken);
        string text;
        try
        {
            text = (await _speech.TranscribeAsync(await _sender.DownloadAsync(message.AudioId, cancellationToken), cancellationToken)).Trim();
        }
        catch (Exception ex) when (ex is SpeechToTextException or WhatsAppException)
        {
            text = "";
        }

        if (text.Length == 0)
        {
            await _sender.SendTextAsync(message.From, WhatsAppText.VoiceNotUnderstood, cancellationToken);
            return true;
        }

        return await AnswerAsync(message, contact, text, typingShown: true, cancellationToken);
    }

    private async Task<bool> AnswerAsync(
        WhatsAppMessage message, WhatsAppContact contact, string text, bool typingShown, CancellationToken cancellationToken)
    {
        if (await ProjectIdAsync(cancellationToken) is not { } projectId)
        {
            await _sender.SendTextAsync(message.From, WhatsAppText.NoProject, cancellationToken);
            return true;
        }

        if (WhatsAppText.StartOverWords.Contains(text, StringComparer.OrdinalIgnoreCase))
        {
            await _chat.StartOverOnWhatsAppAsync(projectId, message.From, cancellationToken);
            await _sender.SendTextAsync(message.From, WhatsAppText.StartedOver, cancellationToken);
            return true;
        }

        if (text.Length > ChatService.MaxQuestionLength)
        {
            await _sender.SendTextAsync(message.From, WhatsAppText.TooLong, cancellationToken);
            return true;
        }

        if (!typingShown)
        {
            await _sender.ShowTypingAsync(message.Id, cancellationToken);
        }

        string reply;
        try
        {
            var chat = await _chat.AskOnWhatsAppAsync(projectId, message.From, contact.Name, text, cancellationToken);
            var answer = chat.Messages[^1];
            reply = answer.Text + Links(projectId, answer.Links);
        }
        catch (LanguageModelException ex)
        {
            reply = ex.Code switch
            {
                ErrorCode.ChatLimitReached => WhatsAppText.LimitReached,
                ErrorCode.ChatNotConfigured => WhatsAppText.NotConfigured,
                _ => WhatsAppText.Unavailable,
            };
        }

        foreach (var part in Split(reply))
        {
            await _sender.SendTextAsync(message.From, part, cancellationToken);
        }

        return true;
    }

    /// <summary>Cuts a long answer into messages WhatsApp accepts, at a paragraph or line break where it can.</summary>
    internal static IReadOnlyList<string> Split(string text, int max = MaxMessageLength)
    {
        var parts = new List<string>();
        var rest = text.Trim();
        while (rest.Length > max)
        {
            var cut = rest.LastIndexOf("\n\n", max, StringComparison.Ordinal);
            if (cut < max / 2)
            {
                cut = rest.LastIndexOf('\n', max - 1);
            }

            if (cut < max / 2)
            {
                cut = rest.LastIndexOf(' ', max - 1);
            }

            if (cut < max / 2)
            {
                cut = max;
            }

            parts.Add(rest[..cut].TrimEnd());
            rest = rest[cut..].TrimStart();
        }

        if (rest.Length > 0)
        {
            parts.Add(rest);
        }

        return parts;
    }

    private string Links(Guid projectId, IReadOnlyList<ChatLink> links)
    {
        var app = _settings.AppUrl?.TrimEnd('/');
        var lines = links
            .Where(l => PagePaths.ContainsKey(l.Page))
            .Select(l => $"{app}/p/{projectId}{(PagePaths[l.Page] is { Length: > 0 } path ? "/" + path : "")}{(l.Query is null ? "" : "?" + l.Query)}")
            .ToList();
        if (string.IsNullOrEmpty(app) || lines.Count == 0)
        {
            return "";
        }

        var text = new StringBuilder("\n\n").Append(WhatsAppText.SeeInApp);
        foreach (var line in lines)
        {
            text.Append('\n').Append(line);
        }

        return text.ToString();
    }

    private async Task<Guid?> ProjectIdAsync(CancellationToken cancellationToken)
    {
        if (_settings.ProjectId is { } id)
        {
            return id;
        }

        var projects = await _projects.GetAllAsync(cancellationToken);
        return projects.MaxBy(p => p.CreatedAt)?.Id;
    }
}
