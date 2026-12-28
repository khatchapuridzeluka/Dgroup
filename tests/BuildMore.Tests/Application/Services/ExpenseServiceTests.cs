using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Services;
using BuildMore.Domain.Common;
using BuildMore.Domain.Expenses;
using BuildMore.Domain.Sales;
using BuildMore.Tests.Application.Fakes;

namespace BuildMore.Tests.Application.Services;

public class ExpenseServiceTests
{
    private readonly FakeData _data = new();
    private readonly ExpenseService _service;

    public ExpenseServiceTests()
    {
        _service = new ExpenseService(new FakeExpenseStore(_data), new FakeExpenseCategoryStore(_data), new FakeProjectStore(_data),
            new FakeDealStore(_data), new FakeExchangeRateStore(_data), new FakeTimeProvider());
    }

    private Guid ProjectId => _data.Project.Id;

    [Fact]
    public async Task Summary_AddsUpTheSameExpensesInEveryWay()
    {
        _data.AddExpense("ბეტონი", 250, date: new DateOnly(2026, 8, 5), supplier: "ქარხანა");
        _data.AddExpense("ბეტონი", 500, date: new DateOnly(2026, 10, 1));
        _data.AddExpense("ხელფასი", 100, Currency.USD, _data.Wages, date: new DateOnly(2026, 10, 2), isConstruction: false);

        var summary = await _service.GetSummaryAsync(ProjectId, new ExpenseQuery(), TestContext.Current.CancellationToken);

        Assert.Equal([250m, 0m, 750m], summary.Months.Select(m => m.Total.AllInGel));
        Assert.Equal([250m, 250m, 1_000m], summary.RunningTotals.Select(m => m.Total.AllInGel));
        Assert.Equal((1_000m, 333.33m), (summary.Total.AllInGel, summary.MonthAverage.AllInGel));
        Assert.Equal((750m, 250m), (summary.Construction.AllInGel, summary.Other.AllInGel));
        Assert.Equal(("ბეტონი", 750m), (summary.Names[0].Name, summary.Names[0].Total.AllInGel));
        Assert.Equal(3, summary.CategoryMonths.Count);
        Assert.Equal(1_000m, summary.CategoryMonths.Sum(c => c.Total.AllInGel));
    }

    [Fact]
    public async Task Totals_UseTheRateOfEachDay()
    {
        _data.Rates.Add(new ExchangeRate(new DateOnly(2025, 1, 22), 2.8m));
        _data.Rates.Add(new ExchangeRate(new DateOnly(2026, 10, 1), 2.6m));
        _data.AddExpense("ბეტონი", 2_800, date: new DateOnly(2025, 1, 22));
        _data.AddExpense("ბეტონი", 2_600, date: new DateOnly(2026, 10, 1));
        _data.AddExpense("ლიფტი", 1_000, Currency.USD, date: new DateOnly(2025, 1, 22));

        var total = (await _service.GetAsync(ProjectId, new ExpenseQuery(), TestContext.Current.CancellationToken)).Total;

        Assert.Equal((5_400m, 1_000m, 3_000m, 8_200m), (total.Gel, total.Usd, total.AllInUsd, total.AllInGel));
    }

    [Fact]
    public async Task Add_WithoutACategory_GetsOther_NotAGuessFromTheWords()
    {
        var added = await _service.AddAsync(ProjectId, Request("ფანერა", 1_500), TestContext.Current.CancellationToken);

        Assert.Equal(_data.Other.Id, added.CategoryId);
        Assert.Equal(1, _data.Saves);
    }

    [Fact]
    public async Task Add_WithATypedCategory_UsesTheOneOfThatName_OrMakesIt()
    {
        var token = TestContext.Current.CancellationToken;

        var existing = await _service.AddAsync(ProjectId, Request("ფანერა", 100) with { CategoryName = "  ყალიბი " }, token);
        var made = await _service.AddAsync(ProjectId, Request("ბეტონი M300", 100) with { CategoryName = "ბეტონი" }, token);
        var again = await _service.AddAsync(ProjectId, Request("ბეტონი M350", 100) with { CategoryName = "ბეტონი", CategoryId = _data.Wages.Id }, token);

        Assert.Equal(_data.Formwork.Id, existing.CategoryId);
        var concrete = Assert.Single(_data.Categories, c => c.Name == "ბეტონი");
        Assert.Equal((concrete.Id, concrete.Id), (made.CategoryId, again.CategoryId));
        Assert.Equal((CategoryKind.Cost, (string?)null), (concrete.Kind, concrete.Key));
        Assert.Equal(_data.Categories.Max(c => c.Position), concrete.Position);
    }

    [Fact]
    public async Task AddMany_InAProjectWithoutCategories_MakesOtherOnce_AndEachTypedNameOnce()
    {
        _data.Categories.Clear();
        var token = TestContext.Current.CancellationToken;

        await _service.AddManyAsync(ProjectId, new AddExpensesRequest
        {
            Expenses = [Request("a", 1), Request("b", 2), Request("c", 3) with { CategoryName = "ქვიშა" }, Request("d", 4) with { CategoryName = "ქვიშა" }],
        }, token);

        Assert.Equal(["სხვა", "ქვიშა"], _data.Categories.Select(c => c.Name));
        Assert.Equal(DefaultCategories.Other, _data.Categories[0].Key);
        Assert.Equal([2, 2], _data.Expenses.GroupBy(e => e.CategoryId).Select(g => g.Count()));
    }

    [Fact]
    public async Task Update_WithATypedCategory_MovesTheExpenseThere()
    {
        var expense = _data.AddExpense("ფანერა", 100, category: _data.Formwork);

        var updated = await _service.UpdateAsync(expense.Id, Request("ფანერა", 100) with { CategoryName = "ხელფასი" }, TestContext.Current.CancellationToken);

        Assert.Equal(_data.Wages.Id, updated.CategoryId);
    }

    [Fact]
    public async Task Add_WithoutACategory_PrefersTheOneTheNameHadLast()
    {
        _data.AddExpense("ფანერა", 100, category: _data.Formwork, date: new DateOnly(2026, 1, 1));
        _data.AddExpense("ფანერა", 100, category: _data.Wages, date: new DateOnly(2026, 2, 1));

        var added = await _service.AddAsync(ProjectId, Request("ფანერა", 1_500), TestContext.Current.CancellationToken);

        Assert.Equal(_data.Wages.Id, added.CategoryId);
    }

    [Theory]
    [InlineData("", 10, ErrorCode.NameRequired)]
    [InlineData("  ", 10, ErrorCode.NameRequired)]
    [InlineData("ფანერა", 0, ErrorCode.AmountRequired)]
    [InlineData("ფანერა", 0.001, ErrorCode.AmountRequired)]
    public async Task Add_RefusesAnExpenseWithoutANameOrAmount(string name, decimal amount, ErrorCode expected)
    {
        var refused = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.AddAsync(ProjectId, Request(name, amount), TestContext.Current.CancellationToken));

        Assert.Equal(expected, refused.Code);
        Assert.Empty(_data.Expenses);
    }

    [Fact]
    public async Task Add_RefusesACategoryOfAnotherProject()
    {
        var refused = await Assert.ThrowsAsync<InvalidRequestException>(() => _service.AddAsync(
            ProjectId, Request("ფანერა", 10) with { CategoryId = Guid.NewGuid() }, TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCode.CategoryMissing, refused.Code);
    }

    [Fact]
    public async Task Add_AcceptsMoneyThatCameBack()
    {
        var added = await _service.AddAsync(ProjectId, Request("ფანერა", -50), TestContext.Current.CancellationToken);

        Assert.Equal(-50, added.Amount);
    }

    [Fact]
    public async Task AddMany_KeepsTheOrderOfTheRows()
    {
        var names = Enumerable.Range(1, 40).Select(i => $"სახელი {i}").ToList();

        await _service.AddManyAsync(
            ProjectId, new AddExpensesRequest { Expenses = names.Select(n => Request(n, 1)).ToList() }, TestContext.Current.CancellationToken);

        Assert.Equal(names, _data.Expenses.OrderBy(e => e.Id).Select(e => e.Name));
        Assert.Equal(1, _data.Saves);
    }

    [Fact]
    public async Task AddMany_AddsNothing_WhenOneRowIsWrong()
    {
        var request = new AddExpensesRequest { Expenses = [Request("ფანერა", 10), Request("", 10)] };

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.AddManyAsync(ProjectId, request, TestContext.Current.CancellationToken));

        Assert.Empty(_data.Expenses);
    }

    [Fact]
    public async Task Update_KeepsTheCategory_WhenItIsLeftOut()
    {
        var expense = _data.AddExpense("ფანერა", 100, category: _data.Wages);

        var updated = await _service.UpdateAsync(expense.Id, Request("ფანერა", 120), TestContext.Current.CancellationToken);

        Assert.Equal(_data.Wages.Id, updated.CategoryId);
        Assert.Equal(120, updated.Amount);
    }

    [Fact]
    public async Task Update_LetsARowImportedWithoutAnAmountBeEdited_ButNoOtherRowLoseItsAmount()
    {
        var withoutAmount = _data.AddExpense("არმატურა", 0);
        var normal = _data.AddExpense("ფანერა", 100);

        var updated = await _service.UpdateAsync(
            withoutAmount.Id, Request("არმატურა", 0) with { Note = "ნისია" }, TestContext.Current.CancellationToken);

        Assert.Equal("ნისია", updated.Note);
        await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.UpdateAsync(normal.Id, Request("ფანერა", 0), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ChangeMany_ChangesOnlyTheGivenFields()
    {
        var first = _data.AddExpense("ფანერა", 100, supplier: "ტუხა");
        var second = _data.AddExpense("ფიცარი", 200, supplier: "ტუხა");

        var changed = await _service.ChangeManyAsync(
            ProjectId, new ChangeExpensesRequest { Ids = [first.Id, second.Id], CategoryId = _data.Formwork.Id },
            TestContext.Current.CancellationToken);

        Assert.Equal(2, changed.Count);
        Assert.All(_data.Expenses, e => Assert.Equal(_data.Formwork.Id, e.CategoryId));
        Assert.Equal(["ფანერა", "ფიცარი"], _data.Expenses.Select(e => e.Name));
        Assert.All(_data.Expenses, e => Assert.Equal("ტუხა", e.Supplier));
    }

    [Fact]
    public async Task DeleteMany_HidesTheExpenses_AndLowersTheTotal()
    {
        var first = _data.AddExpense("ფანერა", 100);
        _data.AddExpense("ფიცარი", 250);

        await _service.DeleteManyAsync(ProjectId, new ExpenseIdsRequest { Ids = [first.Id] }, TestContext.Current.CancellationToken);
        var list = await _service.GetAsync(ProjectId, new ExpenseQuery(), TestContext.Current.CancellationToken);

        Assert.Equal(1, list.Total.Count);
        Assert.Equal(250, list.Total.Gel);
    }

    [Fact]
    public async Task Get_KeepsLariAndDollarsApart_AndAddsThemAtTheProjectsRate()
    {
        _data.AddExpense("ფანერა", 250);
        _data.AddExpense("მიწა", 1_000, Currency.USD);

        var list = await _service.GetAsync(ProjectId, new ExpenseQuery(), TestContext.Current.CancellationToken);

        Assert.Equal(250, list.Total.Gel);
        Assert.Equal(1_000, list.Total.Usd);
        Assert.Equal(1_100, list.Total.AllInUsd);
        Assert.Equal(2_750, list.Total.AllInGel);
    }

    [Fact]
    public async Task Summary_HasEveryMonth_AlsoThoseWithoutExpenses()
    {
        _data.AddExpense("ფანერა", 100, date: new DateOnly(2026, 1, 15));
        _data.AddExpense("ფანერა", 300, date: new DateOnly(2026, 4, 2));

        var summary = await _service.GetSummaryAsync(ProjectId, new ExpenseQuery(), TestContext.Current.CancellationToken);

        Assert.Equal([100m, 0m, 0m, 300m], summary.Months.Select(m => m.Total.Gel));
    }

    [Fact]
    public async Task Paste_ReadsTheRows_WithTheCategoriesTheirNamesHad_AndMarksMoneyFromBuyers()
    {
        _data.AddDeal(_data.AddUnit(37), "ნოდარ დანელია", 39_700);
        _data.AddExpense("ფანერა", 50, category: _data.Formwork, date: new DateOnly(2026, 11, 1));
        var text = "07.12.2026\t\tფანერა\t10 ფურცელი\t1,000.00\n\t\tდანელიამ\t\t\t\t1000\n\t\tხელფასი\tდღიური მუშა\t140";

        var paste = await _service.ReadPasteAsync(ProjectId, new PasteExpensesRequest { Text = text }, TestContext.Current.CancellationToken);

        Assert.Equal([false, true, false], paste.Rows.Select(r => r.LooksLikePayment));
        Assert.Equal([_data.Formwork.Id, null], paste.Rows.Where(r => !r.LooksLikePayment).Select(r => r.Expense.CategoryId));
        Assert.Equal(1_140, paste.Total.Gel);
        Assert.Single(_data.Expenses);
    }

    private static ExpenseRequest Request(string name, decimal amount)
    {
        return new ExpenseRequest
        {
            Date = new DateOnly(2026, 12, 7), Name = name, Amount = amount, Currency = Currency.GEL, IsConstruction = true,
        };
    }
}
