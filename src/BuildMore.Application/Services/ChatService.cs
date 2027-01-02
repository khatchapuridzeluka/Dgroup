using System.Globalization;
using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.Models;
using BuildMore.Application.Prompts;
using BuildMore.Application.Tools;
using BuildMore.Domain.Chat;

namespace BuildMore.Application.Services;

public class ChatService : IChatService
{
    internal const int MaxQuestionLength = 8_000;
    internal const int MaxHistoryMessages = 20;
    private const int MaxHistoryLength = 40_000;

    /// <summary>After this long without a message, a WhatsApp number starts a new conversation.</summary>
    public static readonly TimeSpan WhatsAppPause = TimeSpan.FromHours(12);

    private readonly IProjectStore _projects;
    private readonly IChatStore _chats;
    private readonly IExpenseDraftStore _drafts;
    private readonly IExpenseDraftService _draftService;
    private readonly ILanguageModel _model;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly ChatContext _context;
    private readonly IReadOnlyList<object> _tools;

    public ChatService(
        IProjectStore projects, IChatStore chats, IExpenseDraftStore drafts, IExpenseDraftService draftService, ILanguageModel model,
        ICurrentUser currentUser, TimeProvider timeProvider, ChatContext context,
        ExpenseTools expenseTools, UnitTools unitTools, SalesTools salesTools, OverviewTools overviewTools, CalculatorTools calculatorTools,
        CashFlowTools cashFlowTools, DraftTools draftTools)
    {
        _context = context;
        _tools = [expenseTools, unitTools, salesTools, overviewTools, calculatorTools, cashFlowTools, draftTools];
        _projects = projects;
        _chats = chats;
        _drafts = drafts;
        _draftService = draftService;
        _model = model;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<ChatResponse> GetAsync(Guid projectId, Guid id, CancellationToken cancellationToken = default)
    {
        var conversation = await FindAsync(projectId, id, cancellationToken);
        return await ToResponseAsync(conversation, await _drafts.GetOfConversationAsync(id, cancellationToken), cancellationToken);
    }

    /// <summary>The call is paid once it is sent, so it is finished and saved even when the window was closed meanwhile.</summary>
    public async Task<ChatResponse> AskAsync(Guid projectId, AskRequest request, CancellationToken cancellationToken = default)
    {
        var question = CheckQuestion(request.Text);
        var conversation = request.ConversationId is { } id
            ? await FindAsync(projectId, id, cancellationToken)
            : new ChatConversation(projectId, _timeProvider.GetUtcNow());
        return await AskAsync(conversation, isNew: request.ConversationId is null, question, _currentUser.Name, onWhatsApp: false, cancellationToken);
    }

    public async Task<ChatResponse> AskOnWhatsAppAsync(Guid projectId, string number, string by, string text, CancellationToken cancellationToken = default)
    {
        var question = CheckQuestion(text);
        var now = _timeProvider.GetUtcNow();
        var current = await _chats.FindOnWhatsAppAsync(projectId, number, now - WhatsAppPause, cancellationToken);
        var conversation = current ?? new ChatConversation(projectId, now, number);
        return await AskAsync(conversation, isNew: current is null, question, by, onWhatsApp: true, cancellationToken);
    }

    public async Task StartOverOnWhatsAppAsync(Guid projectId, string number, CancellationToken cancellationToken = default)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        _chats.Add(new ChatConversation(projectId, _timeProvider.GetUtcNow(), number));
        await _chats.SaveChangesAsync(cancellationToken);
    }

    private async Task<ChatResponse> AskAsync(
        ChatConversation conversation, bool isNew, string question, string by, bool onWhatsApp, CancellationToken cancellationToken)
    {
        var projectId = conversation.ProjectId;
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var askedAt = _timeProvider.GetUtcNow();
        await CheckAllowedAsync(cancellationToken);

        var today = _timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var messages = Recent(conversation.Messages);
        messages.Add(new ModelMessage { Role = ChatRole.User, Text = question });
        var drafts = (isNew ? [] : await _drafts.GetOfConversationAsync(conversation.Id, cancellationToken)).ToList();
        _context.Begin(projectId, drafts.Select(d => new DraftInProgress { Stored = d, Number = d.Number, Values = d.Values, State = d.StateAt(askedAt) }));
        var draftsNow = DraftTools.Describe(_context.Drafts);
        var started = _timeProvider.GetTimestamp();
        ModelReply reply;
        try
        {
            reply = await _model.ChatAsync(PromptLibrary.Chat(project.Name, today, onWhatsApp, draftsNow), messages, _tools, CancellationToken.None);
        }
        catch (LanguageModelException ex)
        {
            _chats.Add(ModelCall.Failed(conversation.Id, _model.ModelId, ex.Message, askedAt, _timeProvider.GetElapsedTime(started)));
            await _chats.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        var exchange = conversation.AddExchange(question, by, askedAt, reply.Text, _timeProvider.GetUtcNow(), _context.Tools, _context.Links);
        if (isNew)
        {
            _chats.Add(conversation);
        }

        KeepDrafts(conversation, exchange[^1], drafts);
        _chats.Add(ModelCall.Answered(
            conversation.Id, exchange[^1].Id, _model.ModelId, reply.Tokens, askedAt, _timeProvider.GetElapsedTime(started)));
        await _chats.SaveChangesAsync(CancellationToken.None);
        return await ToResponseAsync(conversation, drafts, CancellationToken.None);
    }

    private void KeepDrafts(ChatConversation conversation, ChatMessage answer, List<ExpenseDraft> drafts)
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var changed in _context.Drafts.Where(d => d.IsTouched))
        {
            var draft = changed.Stored;
            if (draft is null)
            {
                draft = new ExpenseDraft(conversation, changed.Number, changed.Values, now);
                _drafts.Add(draft);
                drafts.Add(draft);
            }

            draft.Change(changed.Values, now);
            draft.ShowUnder(answer);
            if (changed.State == ExpenseDraftState.Discarded)
            {
                draft.MoveTo(ExpenseDraftState.Discarded, now);
            }
        }
    }

    private static string CheckQuestion(string? text)
    {
        var question = text?.Trim();
        if (string.IsNullOrEmpty(question))
        {
            throw new InvalidRequestException(ErrorCode.QuestionRequired, "The question is empty.");
        }

        return question.Length <= MaxQuestionLength
            ? question
            : throw new InvalidRequestException(ErrorCode.TextTooLong, $"A question can have at most {MaxQuestionLength} characters.");
    }

    /// <summary>The newest messages that fit, starting with a question, so a long conversation does not cost more and more.</summary>
    private static List<ModelMessage> Recent(IReadOnlyList<ChatMessage> messages)
    {
        var length = 0;
        return messages
            .Reverse()
            .Take(MaxHistoryMessages)
            .TakeWhile(m => (length += m.Text.Length) <= MaxHistoryLength)
            .Reverse()
            .SkipWhile(m => m.Role != ChatRole.User)
            .Select(m => new ModelMessage { Role = m.Role, Text = m.Text })
            .ToList();
    }

    private async Task<ChatResponse> ToResponseAsync(
        ChatConversation conversation, IReadOnlyList<ExpenseDraft> drafts, CancellationToken cancellationToken)
    {
        var shown = (await _draftService.DescribeAsync(conversation.ProjectId, drafts, cancellationToken)).ToDictionary(d => d.Id);
        var byMessage = drafts.Where(d => shown.ContainsKey(d.Id))
            .GroupBy(d => d.MessageId, d => shown[d.Id])
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ExpenseDraftResponse>)g.ToList());
        return new ChatResponse
        {
            Id = conversation.Id,
            Messages = conversation.Messages
                .Select(m => new ChatMessageResponse
                {
                    Id = m.Id, Role = m.Role, Text = m.Text, By = m.By, CreatedAt = m.CreatedAt, Tools = m.Tools, Links = m.Links,
                    Drafts = byMessage.GetValueOrDefault(m.Id, []),
                })
                .ToList(),
        };
    }

    private async Task<ChatConversation> FindAsync(Guid projectId, Guid id, CancellationToken cancellationToken)
    {
        var conversation = await _chats.FindAsync(id, cancellationToken);
        return conversation?.ProjectId == projectId
            ? conversation
            : throw new RecordNotFoundException($"Conversation {id} does not exist in this project.");
    }

    private async Task CheckAllowedAsync(CancellationToken cancellationToken)
    {
        if (!_model.IsConfigured)
        {
            throw new LanguageModelException(ErrorCode.ChatNotConfigured, "No Anthropic API key is set (Anthropic:ApiKey in user-secrets).");
        }

        var now = _timeProvider.GetLocalNow();
        var midnight = new DateTimeOffset(now.Date, now.Offset);
        if (await _chats.CountCallsSinceAsync(midnight, cancellationToken) >= _model.DailyQuestions)
        {
            throw new LanguageModelException(ErrorCode.ChatLimitReached, $"Today's {_model.DailyQuestions} questions are used up.");
        }
    }
}
