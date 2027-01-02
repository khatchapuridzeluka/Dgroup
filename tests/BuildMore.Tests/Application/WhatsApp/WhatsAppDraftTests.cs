using BuildMore.Application.Services;
using BuildMore.Application.Tools;
using BuildMore.Application.WhatsApp;
using BuildMore.Domain.Chat;
using BuildMore.Domain.Common;
using BuildMore.Tests.Application.Fakes;

namespace BuildMore.Tests.Application.WhatsApp;

/// <summary>Adding an expense in a WhatsApp conversation, from the first message to the last button.</summary>
public class WhatsAppDraftTests
{
    private const string Luka = "995500000001";
    private const string Nika = "995500000002";

    private readonly FakeData _data = new();
    private readonly FakeLanguageModel _model = new();
    private readonly FakeTimeProvider _clock = new();
    private readonly FakeWhatsAppSender _sender = new();
    private readonly FakeCurrentUser _user = new();
    private readonly FakeExpenseDraftStore _drafts;
    private readonly DraftTools _tools;
    private readonly WhatsAppService _service;
    private int _messages;
    private string _toolResult = "";

    public WhatsAppDraftTests()
    {
        var chats = new FakeChatStore(_data);
        var tools = new ChatTools(_data);
        _tools = tools.Drafts;
        _drafts = new FakeExpenseDraftStore(_data);
        var drafts = new ExpenseDraftService(_drafts, tools.ExpenseService, new FakeExpenseStore(_data), new FakeExpenseCategoryStore(_data),
            chats, _user, _clock);
        var chat = new ChatService(new FakeProjectStore(_data), chats, _drafts, drafts, _model, _user, _clock, tools.Context,
            tools.Expenses, tools.Units, tools.Sales, tools.Overview, tools.Calculator, tools.CashFlow, tools.Drafts);
        var settings = new WhatsAppSettings
        {
            Contacts = [new WhatsAppContact { Number = Luka, Name = "ლუკა" }, new WhatsAppContact { Number = Nika, Name = "ნიკა" }],
        };
        _service = new WhatsAppService(settings, chat, new FakeProjectStore(_data), _sender, new FakeSpeechToText(), drafts, _user);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OnlyAnAmount_IsAskedAbout_AndShownOnlyWhenComplete_WithTheEmptyOptionalFields()
    {
        await SayAsync("დამიმატე ხარჯი 3000 ლარი", amount: 3000);

        Assert.Contains("Required and missing: name.", _toolResult);
        Assert.Contains("Optional and empty: category, supplier, payer, method, note.", _toolResult);
        Assert.Equal("პასუხი", Assert.Single(_sender.Sent).Text);
        Assert.Empty(_sender.Buttons);

        await SayAsync("ცემენტი", draft: 1, name: "ცემენტი");

        Assert.Contains("Draft 1 (open, not saved)", _model.SystemPrompt);
        Assert.Equal(
            "*ახალი ხარჯი*\nდასახელება: ცემენტი\nთანხა: *₾3,000*\nთარიღი: 07.12.2026\nსახე: სამშენებლო\n\nარ არის მითითებული: "
            + "კატეგორია, კომპანია / დეტალი, ვინ გადაიხადა, გადახდის მეთოდი, შენიშვნა. თუ გინდა, მომწერე და დავამატებ.",
            _sender.Sent[^1].Text);
        Assert.Equal(["თანხმობა", "წაშლა"], Assert.Single(_sender.Buttons).Select(b => b.Title));
        Assert.Empty(_data.Expenses);
    }

    [Fact]
    public async Task Agreeing_SavesTheExpenseOnce_UnderThePersonsName_AndCanBeUndone()
    {
        await SayAsync("ხელფასი 3000", name: "ხელფასი", amount: 3000, category: "ხელფ", payer: "გია", method: "cash");
        await PressAsync("თანხმობა");

        var expense = Assert.Single(_data.Expenses);
        Assert.Equal(("ხელფასი", 3000m, Currency.GEL, _data.Wages.Id, "გია", PaymentMethod.Cash, true),
            (expense.Name, expense.Amount, expense.Currency, expense.CategoryId, expense.PaidBy, expense.Method, expense.IsConstruction));
        Assert.Equal(_drafts.Drafts[0].Id, expense.Id);
        Assert.Equal("ლუკა (ასისტენტით)", _user.Name);
        Assert.Equal("შენახულია: ხელფასი, ₾3,000", _sender.Sent[^1].Text);

        await PressAsync("თანხმობა", message: 0);
        Assert.Single(_data.Expenses);

        await PressAsync("გაუქმება");
        Assert.True(expense.IsDeleted);
        Assert.Equal("გაუქმებულია, ხარჯი წაიშალა: ხელფასი, ₾3,000", _sender.Sent[^1].Text);
        Assert.Single(_model.Sent);
    }

    [Fact]
    public async Task AMisheardAmount_IsCorrectedInTheSameDraft_AndItsOldButtonSavesNothing()
    {
        await SayAsync("ცემენტი 300", name: "ცემენტი", amount: 300, supplier: "ჰაიდელბერგი");
        await SayAsync("არა, 3000", draft: 1, amount: 3000);

        await PressAsync("თანხმობა", message: 0);

        Assert.Empty(_data.Expenses);
        Assert.StartsWith("ეს ვერსია მას შემდეგ შეიცვალა", _sender.Sent[^2].Text);
        Assert.Contains("₾3,000", _sender.Sent[^1].Text);

        await PressAsync("თანხმობა");

        var expense = Assert.Single(_data.Expenses);
        Assert.Equal((3000m, "ჰაიდელბერგი"), (expense.Amount, expense.Supplier));
        Assert.Single(_drafts.Drafts);
    }

    [Fact]
    public async Task Discarding_ByButtonOrInWords_SavesNothing_AndCannotBeAgreedToAfterwards()
    {
        await SayAsync("ცემენტი 300", name: "ცემენტი", amount: 300);
        await PressAsync("წაშლა");
        Assert.Equal("წაშლილია, არ შენახულა: ცემენტი, ₾300", _sender.Sent[^1].Text);
        await PressAsync("თანხმობა", message: 0);
        Assert.StartsWith("წაშლილია", _sender.Sent[^1].Text);

        await SayAsync("ქვიშა 200", name: "ქვიშა", amount: 200);
        _model.OnAsk = () => _tools.DiscardDraft(2);
        await HandleAsync(new WhatsAppMessage { Id = "x", From = Luka, Type = "text", Text = "აღარ მინდა" });
        Assert.Equal("წაშლილია, არ შენახულა: ქვიშა, ₾200", _sender.Sent[^1].Text);

        Assert.Empty(_data.Expenses);
    }

    [Fact]
    public async Task AnotherPersonsButton_AnUnknownOne_AndOneOlderThanADay_SaveNothing()
    {
        await SayAsync("ცემენტი 300", name: "ცემენტი", amount: 300);
        var confirm = _sender.Buttons[0][0].Id;

        await HandleAsync(new WhatsAppMessage { Id = "a", From = Nika, Type = "interactive", ButtonId = confirm });
        Assert.StartsWith("ეს ხარჯი ვეღარ ვიპოვე", _sender.Sent[^1].Text);
        await HandleAsync(new WhatsAppMessage { Id = "b", From = Luka, Type = "interactive", ButtonId = "draft:confirm:x:1" });
        Assert.StartsWith("ეს ხარჯი ვეღარ ვიპოვე", _sender.Sent[^1].Text);

        _clock.Now = _clock.Now.Add(ExpenseDraft.Lifetime).AddMinutes(1);
        await PressAsync("თანხმობა");
        Assert.StartsWith("ეს ხარჯი ერთ დღეზე მეტია", _sender.Sent[^1].Text);
        Assert.Empty(_data.Expenses);
    }

    [Fact]
    public async Task TwoExpensesInOneMessage_GetTheirOwnButtons()
    {
        _model.OnAsk = () =>
        {
            Draft(name: "ცემენტი", amount: 3000);
            Draft(name: "ტრანსპორტი", amount: 200, currency: "USD");
        };
        await HandleAsync(new WhatsAppMessage { Id = "1", From = Luka, Type = "text", Text = "ცემენტი 3000 და ტრანსპორტი 200 დოლარი" });

        Assert.Equal(2, _sender.Buttons.Count);
        await PressAsync("თანხმობა", message: 1);
        Assert.Equal(("ტრანსპორტი", Currency.USD), (Assert.Single(_data.Expenses).Name, _data.Expenses[0].Currency));
    }

    [Fact]
    public async Task ACategoryNobodyHas_IsNotAddedWithoutAsking_AndBadValuesAreRefused()
    {
        await SayAsync("ცემენტი 300 ბეტონი", name: "ცემენტი", amount: 300, category: "ბეტონი");
        Assert.Contains("Not drafted: no category matches", _toolResult);
        Assert.Empty(_drafts.Drafts);

        await SayAsync("კი, დაამატე", name: "ცემენტი", amount: 300, category: "ბეტონი", newCategory: true);
        Assert.Contains("კატეგორია: ბეტონი (ახალი)", _sender.Sent[^1].Text);
        await PressAsync("თანხმობა");
        Assert.Equal("ბეტონი", _data.Categories[^1].Name);

        await SayAsync("ნული", name: "ცემენტი", amount: 0);
        Assert.StartsWith("Not drafted", _toolResult);
        await SayAsync("შეცვალე 1", draft: 1, amount: 5);
        Assert.Contains("already saved as an expense", _toolResult);
    }

    [Fact]
    public async Task WhenTheModelFails_TheDraftStaysAsItWas()
    {
        await SayAsync("ცემენტი 300", name: "ცემენტი", amount: 300);
        _model.IsDown = true;
        await SayAsync("არა, 3000", draft: 1, amount: 3000);
        await PressAsync("თანხმობა");

        Assert.Equal(300, Assert.Single(_data.Expenses).Amount);
    }

    [Fact]
    public void ADraftWithTheLongestTexts_FitsAboveTheButtons()
    {
        var (text, buttons) = DraftMessage.Of(new()
        {
            Id = Guid.NewGuid(), Version = int.MaxValue, State = ExpenseDraftState.Open, Name = new string('ა', 160), Amount = -999_999_999.99m,
            Currency = Currency.USD, Date = new DateOnly(2026, 12, 7), Category = new string('ა', 60), IsNewCategory = true,
            Supplier = new string('ა', 200), IsConstruction = false, PaidBy = new string('ა', 80), Method = PaymentMethod.Transfer,
            Note = new string('ა', 1000),
        });

        Assert.True(text.Length <= DraftMessage.MaxLength);
        Assert.All(buttons, b => Assert.True(b.Title.Length <= 20 && b.Id.Length <= 256));
    }

    /// <summary>The model leaves out what nobody said, and a parameter without a default would make such a call fail.</summary>
    [Fact]
    public void EveryFieldOfTheDraftTool_MayBeLeftOut()
    {
        Assert.All(typeof(DraftTools).GetMethod(nameof(DraftTools.DraftExpenseAsync))!.GetParameters(), p => Assert.True(p.HasDefaultValue, p.Name));
    }

    private Task SayAsync(
        string text, int? draft = null, string? name = null, decimal? amount = null, string? category = null, bool? newCategory = null,
        string? supplier = null, string? payer = null, string? method = null)
    {
        _model.OnAsk = () => Draft(draft, name, amount, null, category, newCategory, supplier, payer, method);
        return HandleAsync(new WhatsAppMessage { Id = $"wamid.{++_messages}", From = Luka, Type = "text", Text = text });
    }

    private void Draft(
        int? draft = null, string? name = null, decimal? amount = null, string? currency = null, string? category = null,
        bool? newCategory = null, string? supplier = null, string? payer = null, string? method = null)
    {
        _toolResult = _tools.DraftExpenseAsync(draft, name, amount, currency, null, category, newCategory, supplier, null, payer, method, null,
            Token).GetAwaiter().GetResult();
    }

    /// <summary>Presses a button of the newest message that has any, or of the given one.</summary>
    private Task PressAsync(string title, int? message = null)
    {
        var button = _sender.Buttons[message ?? (_sender.Buttons.Count - 1)].Single(b => b.Title == title);
        return HandleAsync(new WhatsAppMessage { Id = $"wamid.{++_messages}", From = Luka, Type = "interactive", ButtonId = button.Id });
    }

    private Task HandleAsync(WhatsAppMessage message)
    {
        return _service.HandleAsync(message, Token);
    }
}
