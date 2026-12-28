using SilverMoon.Application.Contracts;
using SilverMoon.Application.Services;
using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Common;
using SilverMoon.Tests.Application.Fakes;

namespace SilverMoon.Tests.Application.Services;

public class BudgetServiceTests
{
    private readonly FakeData _data = new();
    private readonly BudgetService _service;

    public BudgetServiceTests()
    {
        _service = new BudgetService(new FakeBudgetStore(_data), new FakeExpenseStore(_data), new FakeProjectStore(_data),
            new FakeExchangeRateStore(_data));
    }

    [Fact]
    public async Task Spent_IsTheExpensesWithTheWords_InTheItemsCurrency()
    {
        _data.AddExpense("პროექტი", 1_000, Currency.USD, supplier: "არქიტექტორი");
        _data.AddExpense("არქიტექტორი", 2_500);
        _data.AddExpense("ბეტონი", 9_000);

        var item = await AddAsync(BudgetStatus.InProgress, "არქიტექტორი");

        Assert.Equal((2_000m, 2, 8_000m), (item.Spent!.Value, item.SpentCount!.Value, item.Remaining));
    }

    [Fact]
    public async Task WithoutWords_NothingIsCounted()
    {
        var item = await AddAsync(BudgetStatus.Planned, null);

        Assert.Null(item.Spent);
        Assert.Equal(10_000, item.Remaining);
    }

    [Fact]
    public async Task NothingIsLeft_OnceItIsDone()
    {
        var item = await AddAsync(BudgetStatus.Done, null);

        Assert.Equal(0, item.Remaining);
    }

    private Task<BudgetItemResponse> AddAsync(BudgetStatus status, string? match)
    {
        return _service.AddAsync(
            _data.Project.Id,
            new BudgetItemRequest { Name = "არქიტექტორი", Amount = 10_000, Currency = Currency.USD, Status = status, Match = match },
            TestContext.Current.CancellationToken);
    }
}
