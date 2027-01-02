using System.Text;
using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.WhatsApp;
using BuildMore.Domain.Chat;

namespace BuildMore.Application.Services;

public class WhatsAppService : IWhatsAppService
{
    internal const int MaxMessageLength = 4_000;

    private static readonly Dictionary<string, string> PagePaths = new()
    {
        ["overview"] = "",
        ["expenses"] = "expenses",
        ["units"] = "units",
        ["sales"] = "sales",
    };

    private readonly WhatsAppSettings _settings;
    private readonly IChatService _chat;
    private readonly IProjectStore _projects;
    private readonly IWhatsAppSender _sender;
    private readonly ISpeechToText _speech;
    private readonly IExpenseDraftService _drafts;
    private readonly ICurrentUser _currentUser;

    public WhatsAppService(
        WhatsAppSettings settings, IChatService chat, IProjectStore projects, IWhatsAppSender sender, ISpeechToText speech,
        IExpenseDraftService drafts, ICurrentUser currentUser)
    {
        _settings = settings;
        _chat = chat;
        _projects = projects;
        _sender = sender;
        _speech = speech;
        _drafts = drafts;
        _currentUser = currentUser;
    }

    public async Task<bool> HandleAsync(WhatsAppMessage message, CancellationToken cancellationToken = default)
    {
        if (_settings.Find(message.From) is not { } contact)
        {
            return false;
        }

        if (message.Type == "interactive")
        {
            await PressAsync(message, contact, cancellationToken);
            return true;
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

    /// <summary>A pressed button goes straight to the draft, without the language model: it is free, exact and not counted as a question.</summary>
    private async Task PressAsync(WhatsAppMessage message, WhatsAppContact contact, CancellationToken cancellationToken)
    {
        if (DraftButton.Read(message.ButtonId) is not { } button
            || await _drafts.FindOnWhatsAppAsync(button.DraftId, message.From, cancellationToken) is null)
        {
            await _sender.SendTextAsync(message.From, WhatsAppText.DraftGone, cancellationToken);
            return;
        }

        _currentUser.ActAs(contact.Name);
        ExpenseDraftResponse draft;
        try
        {
            draft = button.Action switch
            {
                DraftButton.Confirm => await _drafts.ConfirmAsync(
                    button.DraftId, new ExpenseDraftRequest { Version = button.Version }, cancellationToken),
                DraftButton.Discard => await _drafts.DiscardAsync(button.DraftId, cancellationToken),
                _ => await _drafts.UndoAsync(button.DraftId, cancellationToken),
            };
        }
        catch (InvalidRequestException ex) when (ex.Code is ErrorCode.DraftChanged or ErrorCode.DraftClosed)
        {
            draft = (await _drafts.FindOnWhatsAppAsync(button.DraftId, message.From, cancellationToken))!;
            if (ex.Code == ErrorCode.DraftChanged)
            {
                await _sender.SendTextAsync(message.From, WhatsAppText.DraftChanged, cancellationToken);
            }
        }
        catch (InvalidRequestException)
        {
            await _sender.SendTextAsync(message.From, WhatsAppText.DraftNotSaved, cancellationToken);
            return;
        }

        await SendDraftAsync(message.From, draft, cancellationToken);
    }

    private async Task SendDraftAsync(string to, ExpenseDraftResponse draft, CancellationToken cancellationToken)
    {
        var (text, buttons) = DraftMessage.Of(draft);
        if (buttons.Count == 0)
        {
            await _sender.SendTextAsync(to, text, cancellationToken);
            return;
        }

        await _sender.SendButtonsAsync(to, text, buttons, cancellationToken);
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
        IReadOnlyList<ExpenseDraftResponse> drafts = [];
        try
        {
            var chat = await _chat.AskOnWhatsAppAsync(projectId, message.From, contact.Name, text, cancellationToken);
            var answer = chat.Messages[^1];
            reply = answer.Text + Links(projectId, answer.Links);
            drafts = answer.Drafts;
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

        foreach (var draft in drafts)
        {
            await SendDraftAsync(message.From, draft, cancellationToken);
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
