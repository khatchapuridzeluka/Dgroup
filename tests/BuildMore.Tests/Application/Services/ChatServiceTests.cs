using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Services;
using BuildMore.Application.Tools;
using BuildMore.Domain.Chat;
using BuildMore.Tests.Application.Fakes;

namespace BuildMore.Tests.Application.Services;

public class ChatServiceTests
{
    private readonly FakeData _data = new();
    private readonly FakeLanguageModel _model = new();
    private readonly FakeChatStore _chats;
    private readonly ChatService _service;
    private readonly ChatContext _context;

    public ChatServiceTests()
    {
        _chats = new FakeChatStore(_data);
        var tools = new ChatTools(_data);
        var user = new FakeCurrentUser();
        var draftStore = new FakeExpenseDraftStore(_data);
        var drafts = new ExpenseDraftService(draftStore, tools.ExpenseService, new FakeExpenseStore(_data), new FakeExpenseCategoryStore(_data),
            _chats, user, new FakeTimeProvider());
        _service = new ChatService(new FakeProjectStore(_data), _chats, draftStore, drafts, _model, user, new FakeTimeProvider(), tools.Context,
            tools.Expenses, tools.Units, tools.Sales, tools.Overview, tools.Calculator, tools.CashFlow, tools.Drafts);
        _context = tools.Context;
    }

    [Fact]
    public async Task Ask_SavesTheQuestionItsAnswerAndTheTokens()
    {
        var chat = await AskAsync("  გამარჯობა  ");

        Assert.Equal([(ChatRole.User, "გამარჯობა", "ლუკა"), (ChatRole.Assistant, "პასუხი", null)], chat.Messages.Select(m => (m.Role, m.Text, m.By)));
        var call = Assert.Single(_chats.Calls);
        Assert.Equal((chat.Id, chat.Messages[1].Id, "fake"), (call.ConversationId, call.MessageId!.Value, call.Model));
        Assert.Equal((100L, 20L, 3L, 4L), (call.InputTokens, call.OutputTokens, call.CacheReadTokens, call.CacheWriteTokens));
        Assert.Equal(chat.Messages, (await _service.GetAsync(_data.Project.Id, chat.Id, TestContext.Current.CancellationToken)).Messages);
    }

    [Fact]
    public async Task TheToolsUsed_AndTheirPages_AreSavedWithTheAnswer()
    {
        _model.OnAsk = () =>
        {
            _context.TryCall("query_expenses");
            _context.Link("expenses", "view=charts");
            _context.Link("expenses", "view=charts");
        };

        var chat = await AskAsync("რაზე დავხარჯეთ ყველაზე მეტი?");

        Assert.Equal(7, _model.Tools.Count);
        Assert.Equal(["query_expenses"], chat.Messages[1].Tools);
        Assert.Equal("view=charts", Assert.Single(chat.Messages[1].Links).Query);
        Assert.Empty(chat.Messages[0].Tools);
    }

    [Fact]
    public async Task Prompt_NamesTheProjectAndTheDay_AndNothingElseOfIt()
    {
        _data.AddDeal(_data.AddUnit(1), "მარინა", 40_000);

        await AskAsync("ვის რამდენი დარჩა?");

        Assert.Contains(_data.Project.Name, _model.SystemPrompt);
        Assert.Contains("2026-12-07", _model.SystemPrompt);
        Assert.DoesNotContain("{{", _model.SystemPrompt);
        Assert.DoesNotContain("მარინა", _model.SystemPrompt);
    }

    [Fact]
    public async Task ALongConversation_IsKept_ButOnlyItsNewestPartIsSent()
    {
        var chat = await AskAsync("1");
        for (var i = 2; i <= 15; i++)
        {
            chat = await AskAsync($"{i}", chat.Id);
        }

        Assert.Equal(30, chat.Messages.Count);
        Assert.Equal(ChatService.MaxHistoryMessages + 1, _model.Sent.Count);
        Assert.Equal((ChatRole.User, "5"), (_model.Sent[0].Role, _model.Sent[0].Text));
        Assert.Equal("15", _model.Sent[^1].Text);
    }

    [Fact]
    public async Task AFailedCall_IsRecorded_AndTheConversationStaysAsItWas()
    {
        var chat = await AskAsync("ერთი");
        _model.IsDown = true;

        await Assert.ThrowsAsync<LanguageModelException>(() => AskAsync("ორი", chat.Id));

        Assert.Equal("Down.", _chats.Calls[1].Error);
        Assert.Equal(2, Assert.Single(_chats.Conversations).Messages.Count);
    }

    [Fact]
    public async Task TheDailyLimit_And_AMissingKey_StopTheQuestionBeforeItCosts()
    {
        _model.DailyQuestions = 1;
        await AskAsync("ერთი");
        Assert.Equal(ErrorCode.ChatLimitReached, (await Assert.ThrowsAsync<LanguageModelException>(() => AskAsync("ორი"))).Code);

        _model.IsConfigured = false;
        Assert.Equal(ErrorCode.ChatNotConfigured, (await Assert.ThrowsAsync<LanguageModelException>(() => AskAsync("სამი"))).Code);
        Assert.Single(_chats.Calls);
    }

    [Fact]
    public async Task AnEmptyOrTooLongQuestion_And_AnotherProjectsConversation_AreRefused()
    {
        Assert.Equal(ErrorCode.QuestionRequired, (await Assert.ThrowsAsync<InvalidRequestException>(() => AskAsync(" "))).Code);
        Assert.Equal(ErrorCode.TextTooLong,
            (await Assert.ThrowsAsync<InvalidRequestException>(() => AskAsync(new string('ა', ChatService.MaxQuestionLength + 1)))).Code);

        var foreign = new ChatConversation(Guid.NewGuid(), DateTimeOffset.UtcNow);
        _chats.Add(foreign);
        await Assert.ThrowsAsync<RecordNotFoundException>(() => AskAsync("ერთი", foreign.Id));
    }

    private Task<ChatResponse> AskAsync(string text, Guid? conversationId = null)
    {
        return _service.AskAsync(
            _data.Project.Id, new AskRequest { Text = text, ConversationId = conversationId }, TestContext.Current.CancellationToken);
    }
}
