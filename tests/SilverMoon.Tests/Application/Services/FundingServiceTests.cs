using SilverMoon.Application.Contracts;
using SilverMoon.Application.Services;
using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Funding;
using SilverMoon.Tests.Application.Fakes;

namespace SilverMoon.Tests.Application.Services;

public class FundingServiceTests
{
    private readonly FakeData _data = new();
    private readonly FundingService _service;

    public FundingServiceTests()
    {
        _service = new FundingService(new FakeFundingStore(_data), new FakeProjectStore(_data), new FakeUnitStore(_data), new FakeDealStore(_data),
            new FakeExpenseStore(_data), new FakeExpenseCategoryStore(_data), new FakeBudgetStore(_data), new FakeExchangeRateStore(_data));
    }

    [Fact]
    public async Task Balance_IsWhatCameInMinusWhatWentBack_AndInterestIsApart()
    {
        var source = _data.AddSource("დათუჩი");
        await AddAsync(source, FundingEntryType.Contribution, 150_000);
        await AddAsync(source, FundingEntryType.Return, 80_000);
        var response = await AddAsync(source, FundingEntryType.Interest, 5_000);

        Assert.Equal((150_000m, 80_000m, 70_000m, 5_000m), (response.Contributed, response.Returned, response.Balance, response.Interest));
    }

    [Fact]
    public async Task Entries_InLari_AreConverted()
    {
        var response = await AddAsync(_data.AddSource("გელა"), FundingEntryType.Contribution, 2_500, Currency.GEL);

        Assert.Equal(1_000, response.Contributed);
    }

    [Fact]
    public async Task Profit_IsTheIncomeMinusCostsAndInterest_SplitByShare()
    {
        _data.AddDeal(_data.AddUnit(1), "მარინა", 100_000);
        _data.AddUnit(2, area: 50, price: 40_000);
        _data.AddExpense("ბეტონი", 50_000, category: _data.Other);
        _data.AddExpense("პროცენტი", 9_000, Currency.USD, _data.Interest);
        await AddAsync(_data.AddSource("გელა", share: 60), FundingEntryType.Interest, 10_000);
        _data.Budget.Add(new BudgetItem(Guid.CreateVersion7(), _data.Project.Id, 1, "სულ", 90_000, Currency.USD, BudgetStatus.Planned, null, null));

        var profit = await _service.GetProfitAsync(_data.Project.Id, null, TestContext.Current.CancellationToken);

        Assert.Equal(140_000, profit.Income);
        Assert.Equal(20_000, profit.Costs);
        Assert.Equal(10_000, profit.Interest);
        Assert.Equal(110_000, profit.Profit);
        Assert.Equal(50_000, profit.PlannedProfit);
        Assert.Equal((66_000m, 30_000m), (profit.Shares[0].Amount, profit.Shares[0].PlannedAmount));
    }

    [Fact]
    public async Task Profit_AtAnotherPrice_ChangesOnlyTheFreeUnits()
    {
        _data.AddDeal(_data.AddUnit(1, area: 50), "მარინა", 100_000);
        _data.AddUnit(2, area: 50, price: 40_000);

        var profit = await _service.GetProfitAsync(_data.Project.Id, 1_000, TestContext.Current.CancellationToken);

        Assert.Equal((100_000m, 50_000m, 1_000m), (profit.Sales, profit.Free, profit.FreePerM2!.Value));
    }

    private Task<FundingSourceResponse> AddAsync(
        FundingSource source, FundingEntryType type, decimal amount, Currency currency = Currency.USD)
    {
        return _service.AddEntryAsync(
            source.Id, new FundingEntryRequest { Type = type, Amount = amount, Currency = currency }, TestContext.Current.CancellationToken);
    }
}
