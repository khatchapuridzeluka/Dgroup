using BuildMore.Application.Services;
using BuildMore.Application.Tools;
using BuildMore.Application.WhatsApp;
using BuildMore.Tests.Application.Fakes;

namespace BuildMore.Tests.Application.WhatsApp;

public class WhatsAppServiceTests
{
    private const string Luka = "995500000001";

    private readonly FakeData _data = new();
    private readonly FakeLanguageModel _model = new();
    private readonly FakeTimeProvider _clock = new();
    private readonly FakeWhatsAppSender _sender = new();
    private readonly FakeSpeechToText _speech = new();
    private readonly FakeChatStore _chats;
    private readonly ChatContext _context;
    private readonly WhatsAppService _service;

    public WhatsAppServiceTests()
    {
        _chats = new FakeChatStore(_data);
        var tools = new ChatTools(_data);
        _context = tools.Context;
        var user = new FakeCurrentUser();
        var draftStore = new FakeExpenseDraftStore(_data);
        var drafts = new ExpenseDraftService(draftStore, tools.ExpenseService, new FakeExpenseStore(_data), new FakeExpenseCategoryStore(_data),
            _chats, user, _clock);
        var chat = new ChatService(new FakeProjectStore(_data), _chats, draftStore, drafts, _model, user, _clock, tools.Context,
            tools.Expenses, tools.Units, tools.Sales, tools.Overview, tools.Calculator, tools.CashFlow, tools.Drafts);
        var settings = new WhatsAppSettings
        {
            AppUrl = "https://buildmore.example/",
            Contacts = [new WhatsAppContact { Number = "+995 500 00 00 01", Name = "ლუკა" }],
        };
        _service = new WhatsAppService(settings, chat, new FakeProjectStore(_data), _sender, _speech, drafts, user);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnAllowedNumber_GetsTheAnswer_WithLinksToTheApp()
    {
        _model.OnAsk = () => _context.Link("expenses", "view=charts");

        Assert.True(await _service.HandleAsync(Text("wamid.1", "რაში დავხარჯეთ ყველაზე მეტი?"), Token));

        var (to, text) = Assert.Single(_sender.Sent);
        Assert.Equal(Luka, to);
        Assert.Equal($"პასუხი\n\nაპში:\nhttps://buildmore.example/p/{_data.Project.Id}/expenses?view=charts", text);
        Assert.Equal(["wamid.1"], _sender.Typing);
        var conversation = Assert.Single(_chats.Conversations);
        Assert.Equal((Luka, "ლუკა"), (conversation.WhatsAppNumber, conversation.Messages[0].By));
        Assert.Contains("This conversation is on WhatsApp", _model.SystemPrompt);
    }

    [Fact]
    public async Task AnotherNumber_IsIgnored_WithoutAnAnswer()
    {
        Assert.False(await _service.HandleAsync(Text("wamid.1", "გამარჯობა") with { From = "995500000002" }, Token));

        Assert.Empty(_sender.Sent);
        Assert.Empty(_chats.Calls);
    }

    [Fact]
    public async Task Messages_ContinueOneConversation_UntilAPause_OrUntilStartingOver()
    {
        await _service.HandleAsync(Text("wamid.1", "პირველი"), Token);
        _clock.Now = _clock.Now.AddHours(2);
        await _service.HandleAsync(Text("wamid.2", "მეორე"), Token);
        Assert.Single(_chats.Conversations);
        Assert.Equal(3, _model.Sent.Count);

        _clock.Now = _clock.Now.Add(ChatService.WhatsAppPause).AddMinutes(1);
        await _service.HandleAsync(Text("wamid.3", "მესამე"), Token);
        Assert.Equal(2, _chats.Conversations.Count);

        await _service.HandleAsync(Text("wamid.4", "ახალი"), Token);
        await _service.HandleAsync(Text("wamid.5", "მეოთხე"), Token);
        Assert.Equal(3, _chats.Conversations.Count);
        Assert.Single(_model.Sent);
        Assert.Contains(_sender.Sent, s => s.Text.StartsWith("დავიწყეთ ახალი საუბარი", StringComparison.Ordinal));
    }

    [Fact]
    public async Task APhoto_AndAnUnavailableAssistant_GetAPlainReply()
    {
        await _service.HandleAsync(new WhatsAppMessage { Id = "wamid.1", From = Luka, Type = "image" }, Token);
        _model.DailyQuestions = 0;
        await _service.HandleAsync(Text("wamid.2", "გამარჯობა"), Token);

        Assert.Equal(2, _sender.Sent.Count);
        Assert.StartsWith("ჯერჯერობით მხოლოდ ტექსტურ და ხმოვან", _sender.Sent[0].Text);
        Assert.StartsWith("დღევანდელი კითხვების ლიმიტი", _sender.Sent[1].Text);
    }

    [Fact]
    public async Task AVoiceMessage_IsHeard_AndAnsweredLikeText()
    {
        _sender.Media["media.1"] = new() { Content = "ვის მართებს ყველაზე მეტი?"u8.ToArray(), MimeType = "audio/ogg; codecs=opus" };

        await _service.HandleAsync(Voice("wamid.1", "media.1"), Token);

        Assert.Equal("პასუხი", Assert.Single(_sender.Sent).Text);
        Assert.Equal(["wamid.1"], _sender.Typing);
        Assert.Equal("ვის მართებს ყველაზე მეტი?", Assert.Single(_chats.Conversations).Messages[0].Text);
        Assert.Contains("A voice message is turned into text automatically", _model.SystemPrompt);
    }

    [Fact]
    public async Task AVoiceMessage_ThatCannotBeHeard_OrWithoutTheService_GetsAPlainReply()
    {
        _sender.Media["media.empty"] = new() { Content = [], MimeType = "audio/ogg" };

        await _service.HandleAsync(Voice("wamid.1", "media.empty"), Token);
        await _service.HandleAsync(Voice("wamid.2", "media.missing"), Token);
        _speech.IsConfigured = false;
        await _service.HandleAsync(Voice("wamid.3", "media.empty"), Token);

        Assert.Equal(3, _sender.Sent.Count);
        Assert.StartsWith("ხმოვანი შეტყობინება ვერ გავიგე", _sender.Sent[0].Text);
        Assert.StartsWith("ხმოვანი შეტყობინება ვერ გავიგე", _sender.Sent[1].Text);
        Assert.StartsWith("ხმოვან შეტყობინებებს ჯერ ვერ", _sender.Sent[2].Text);
        Assert.Empty(_chats.Calls);
    }

    [Fact]
    public void ALongAnswer_IsSplit_AtLineBreaks()
    {
        var paragraph = new string('ა', 1_500);
        var parts = WhatsAppService.Split(string.Join("\n\n", Enumerable.Repeat(paragraph, 5)));

        Assert.Equal([3_002, 3_002, 1_500], parts.Select(p => p.Length));
        Assert.All(WhatsAppService.Split(new string('ბ', 9_000)), p => Assert.True(p.Length <= WhatsAppService.MaxMessageLength));
    }

    private static WhatsAppMessage Voice(string id, string mediaId)
    {
        return new WhatsAppMessage { Id = id, From = Luka, Type = "audio", AudioId = mediaId };
    }

    private static WhatsAppMessage Text(string id, string text)
    {
        return new WhatsAppMessage { Id = id, From = Luka, Type = "text", Text = text };
    }
}
