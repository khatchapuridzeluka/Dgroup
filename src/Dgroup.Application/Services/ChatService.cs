using System.Globalization;
using Dgroup.Application.Contracts;
using Dgroup.Application.Exceptions;
using Dgroup.Application.Interfaces;
using Dgroup.Application.Interfaces.Services;
using Dgroup.Application.Models;
using Dgroup.Application.Prompts;
using Dgroup.Application.Tools;
using Dgroup.Domain.Chat;

namespace Dgroup.Application.Services;

public class ChatService : IChatService
{
    internal const int MaxQuestionLength = 8_000;
    internal const int MaxHistoryMessages = 20;
    private const int MaxHistoryLength = 40_000;

    private readonly IProjectStore _projects;
    private readonly IChatStore _chats;
    private readonly ILanguageModel _model;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly ChatContext _context;
    private readonly IReadOnlyList<object> _tools;

    public ChatService(
        IProjectStore projects, IChatStore chats, ILanguageModel model, ICurrentUser currentUser, TimeProvider timeProvider, ChatContext context,
        ExpenseTools expenseTools, UnitTools unitTools, SalesTools salesTools, OverviewTools overviewTools, CalculatorTools calculatorTools,
        CashFlowTools cashFlowTools, BudgetTools budgetTools, FundingTools fundingTools)
    {
        _context = context;
        _tools = [expenseTools, unitTools, salesTools, overviewTools, calculatorTools, cashFlowTools, budgetTools, fundingTools];
        _projects = projects;
        _chats = chats;
        _model = model;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<ChatResponse> GetAsync(Guid projectId, Guid id, CancellationToken cancellationToken = default)
    {
        return ToResponse(await FindAsync(projectId, id, cancellationToken));
    }

    /// <summary>The call is paid once it is sent, so it is finished and saved even when the window was closed meanwhile.</summary>
    public async Task<ChatResponse> AskAsync(Guid projectId, AskRequest request, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var question = CheckQuestion(request.Text);
        var askedAt = _timeProvider.GetUtcNow();
        var conversation = request.ConversationId is { } id
            ? await FindAsync(projectId, id, cancellationToken)
            : new ChatConversation(projectId, askedAt);
        await CheckAllowedAsync(cancellationToken);

        var today = _timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var messages = Recent(conversation.Messages);
        messages.Add(new ModelMessage { Role = ChatRole.User, Text = question });
        _context.Begin(projectId);
        var started = _timeProvider.GetTimestamp();
        ModelReply reply;
        try
        {
            reply = await _model.ChatAsync(PromptLibrary.Chat(project.Name, today), messages, _tools, CancellationToken.None);
        }
        catch (LanguageModelException ex)
        {
            _chats.Add(ModelCall.Failed(conversation.Id, _model.ModelId, ex.Message, askedAt, _timeProvider.GetElapsedTime(started)));
            await _chats.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        var exchange = conversation.AddExchange(question, _currentUser.Name, askedAt, reply.Text, _timeProvider.GetUtcNow(), _context.Tools, _context.Links);
        if (request.ConversationId is null)
        {
            _chats.Add(conversation);
        }

        _chats.Add(ModelCall.Answered(
            conversation.Id, exchange[^1].Id, _model.ModelId, reply.Tokens, askedAt, _timeProvider.GetElapsedTime(started)));
        await _chats.SaveChangesAsync(CancellationToken.None);
        return ToResponse(conversation);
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

    private static ChatResponse ToResponse(ChatConversation conversation)
    {
        return new ChatResponse
        {
            Id = conversation.Id,
            Messages = conversation.Messages
                .Select(m => new ChatMessageResponse
                {
                    Id = m.Id, Role = m.Role, Text = m.Text, By = m.By, CreatedAt = m.CreatedAt, Tools = m.Tools, Links = m.Links,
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
