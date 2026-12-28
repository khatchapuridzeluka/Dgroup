using SilverMoon.Application.Services;
using SilverMoon.Application.Tools;

namespace SilverMoon.Tests.Application.Fakes;

/// <summary>The assistant's tools over the fake data, built like the app builds them.</summary>
public class ChatTools
{
    public ChatTools(FakeData data)
    {
        var expenses = new ExpenseService(new FakeExpenseStore(data), new FakeExpenseCategoryStore(data), new FakeProjectStore(data),
            new FakeDealStore(data), new FakeExchangeRateStore(data), new FakeTimeProvider());
        var categories = new ExpenseCategoryService(new FakeExpenseCategoryStore(data), new FakeExpenseStore(data), new FakeProjectStore(data));
        var units = new UnitService(new FakeUnitStore(data), new FakeDealStore(data), new FakeProjectStore(data));
        var deals = new DealService(new FakeDealStore(data), new FakeUnitStore(data), new FakeProjectStore(data));
        var dashboard = new DashboardService(new FakeProjectStore(data), new FakeUnitStore(data), new FakeDealStore(data),
            new FakeExpenseStore(data), new FakeExpenseCategoryStore(data), new FakeExchangeRateStore(data));
        var funding = new FundingService(new FakeFundingStore(data), new FakeProjectStore(data), new FakeUnitStore(data), new FakeDealStore(data),
            new FakeExpenseStore(data), new FakeExpenseCategoryStore(data), new FakeBudgetStore(data), new FakeExchangeRateStore(data));
        var budget = new BudgetService(new FakeBudgetStore(data), new FakeExpenseStore(data), new FakeProjectStore(data), new FakeExchangeRateStore(data));
        Context.Begin(data.Project.Id);
        Expenses = new ExpenseTools(expenses, categories, Context);
        Units = new UnitTools(units, Context);
        Sales = new SalesTools(deals, Context);
        Overview = new OverviewTools(dashboard, funding, budget, Context);
        Calculator = new CalculatorTools(Context);
        CashFlow = new CashFlowTools(dashboard, funding, Context);
        Budget = new BudgetTools(budget, Context);
        Funding = new FundingTools(funding, Context);
    }

    public ChatContext Context { get; } = new();

    public ExpenseTools Expenses { get; }

    public UnitTools Units { get; }

    public SalesTools Sales { get; }

    public OverviewTools Overview { get; }

    public CalculatorTools Calculator { get; }

    public CashFlowTools CashFlow { get; }

    public BudgetTools Budget { get; }

    public FundingTools Funding { get; }
}
