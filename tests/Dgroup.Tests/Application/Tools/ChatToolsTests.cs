using Dgroup.Application.Tools;
using Dgroup.Domain.Common;
using Dgroup.Domain.Sales;
using Dgroup.Tests.Application.Fakes;

namespace Dgroup.Tests.Application.Tools;

public class ChatToolsTests
{
    private readonly FakeData _data = new();
    private readonly ChatTools _tools;

    public ChatToolsTests()
    {
        _tools = new ChatTools(_data);
        _data.Rates.Add(new ExchangeRate(new DateOnly(2025, 1, 1), 2.5m));
        _data.AddExpense("ხელფასი", 5_000, category: _data.Wages, date: new DateOnly(2026, 3, 2));
        _data.AddExpense("ფიცარი", 900, category: _data.Formwork, supplier: "ხე-ტყე", date: new DateOnly(2026, 3, 9));
        _data.AddExpense("ლიფტი", 1_000, Currency.USD, date: new DateOnly(2026, 4, 1));
        _data.AddExpense("ფანერა", 300, category: _data.Formwork, supplier: "ხე-ტყე", date: new DateOnly(2026, 4, 5));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Expenses_ByCategory_AreRankedAndSummedInCode()
    {
        var text = await _tools.Expenses.QueryExpensesAsync(null, null, null, null, null, null, "category", null, Token);

        Assert.Contains("All of them: 4 expenses, ₾6,200 and $1,000; together ₾8,700 or $3,480 at the rate of each day.", text);
        Assert.Contains("#1 ხელფასი: ₾5,000, 57.5% of all, 1 expenses", text);
        Assert.Contains("#2 სხვა: $1,000", text);
        Assert.Contains("#3 ყალიბი", text);
        Assert.Equal("expenses", Assert.Single(_tools.Context.Links).Page);
    }

    [Fact]
    public async Task Expenses_TheLargestSingleOnes_AndAMonthsRank_AreGivenReady()
    {
        var largest = await _tools.Expenses.QueryExpensesAsync(null, null, null, null, null, null, null, 3, Token);
        var months = await _tools.Expenses.QueryExpensesAsync("2026-03-01", "2026-04-30", null, null, null, null, "month", null, Token);

        Assert.Contains("3. ₾900, ფიცარი, ხე-ტყე", largest);
        Assert.Contains("1. ₾5,000, ხელფასი", largest);
        Assert.Contains("#1 03.2026: ₾5,900", months);
        Assert.Contains("#2 04.2026: ₾300 and $1,000", months);
    }

    [Fact]
    public async Task Expenses_ACategoryByName_AndWrongInput_AreExplainedToTheModel()
    {
        var formwork = await _tools.Expenses.QueryExpensesAsync(null, null, "ყალიბ", null, null, null, null, null, Token);
        var unknown = await _tools.Expenses.QueryExpensesAsync(null, null, "ბეტონ", null, null, null, null, null, Token);
        var date = await _tools.Expenses.QueryExpensesAsync("09.03.2026", null, null, null, null, null, null, null, Token);

        Assert.Contains("All of them: 2 expenses, ₾1,200.", formwork);
        Assert.StartsWith("Not run: no category matches 'ბეტონ'. The categories are: ", unknown);
        Assert.Equal("Not run: write the dates as yyyy-MM-dd.", date);
        Assert.Contains("category=", _tools.Context.Links[0].Query);
    }

    [Fact]
    public async Task Sales_RankTheDebts_AndListPaymentsForOneBuyer()
    {
        _data.AddDeal(_data.AddUnit(1, area: 50, price: 40_000), "მარინა", 40_000, DealKind.Sale, 10_000, 5_000);
        _data.AddDeal(_data.AddUnit(2, area: 60, price: 50_000), "გიგა", 50_000, DealKind.Sale, 49_000);

        var all = await _tools.Sales.QuerySalesAsync(null, "owing", null, null, Token);
        var one = await _tools.Sales.QuerySalesAsync("მარინ", null, null, null, Token);

        Assert.Contains("1. მარინა, Apartment N1, Sale: price $40,000, paid $15,000 (", all);
        Assert.Contains("owes $25,000", all);
        Assert.Contains("2. გიგა", all);
        Assert.Contains("   - $5,000 on ", one);
    }

    [Fact]
    public async Task Units_AreFilteredSortedAndAveraged()
    {
        _data.AddUnit(1, area: 50, price: 40_000);
        _data.AddUnit(2, area: 100, price: 70_000);
        _data.AddDeal(_data.AddUnit(3, area: 80, price: 60_000), "ნინო", 64_000);

        var text = await _tools.Units.QueryUnitsAsync("apartment", "free", null, "perM2", null, Token);

        Assert.Contains("Matching the filters: 2 units, 150 m², $110,000, on average $733.33/m².", text);
        Assert.Contains("1. Apartment N1, floor 2, 50 m², $40,000 ($800/m²), Free", text);
    }

    [Theory]
    [InlineData("89.3 * 800", "89.3 * 800 = 71,440")]
    [InlineData("(1000 - 250) / 3", "(1000 - 250) / 3 = 250")]
    [InlineData("10 / 4", "10 / 4 = 2.5")]
    [InlineData("1 / 0", "Not run")]
    [InlineData("Convert(1, 'System.Int32')", "Not run: use only numbers")]
    public void Calculate_WorksArithmeticOutExactly(string expression, string expected)
    {
        Assert.StartsWith(expected, _tools.Calculator.Calculate(expression));
    }

    [Fact]
    public async Task AfterTooManyCalls_TheToolsStop()
    {
        for (var i = 0; i < ChatContext.MaxToolCalls; i++)
        {
            _tools.Calculator.Calculate("1 + 1");
        }

        Assert.Equal(ToolText.TooManyCalls, _tools.Calculator.Calculate("1 + 1"));
        Assert.Equal(ToolText.TooManyCalls, await _tools.Overview.GetOverviewAsync(Token));
    }

    [Fact]
    public async Task Overview_TellsTheWholeProject()
    {
        var text = await _tools.Overview.GetOverviewAsync(Token);

        Assert.Contains("Spent: 4 expenses, ₾6,200 and $1,000;", text);
        Assert.Contains("Expected profit (dollars):", text);
    }
}
