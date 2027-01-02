using BuildMore.Application.Services;
using BuildMore.Application.Tools;

namespace BuildMore.Tests.Application.Fakes;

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
        Context.Begin(data.Project.Id);
        Expenses = new ExpenseTools(expenses, categories, Context);
        Units = new UnitTools(units, Context);
        Sales = new SalesTools(deals, Context);
        Overview = new OverviewTools(dashboard, Context);
        Calculator = new CalculatorTools(Context);
        CashFlow = new CashFlowTools(dashboard, Context);
        Drafts = new DraftTools(categories, Context, new FakeTimeProvider());
        ExpenseService = expenses;
    }

    public ChatContext Context { get; } = new();

    public ExpenseTools Expenses { get; }

    public UnitTools Units { get; }

    public SalesTools Sales { get; }

    public OverviewTools Overview { get; }

    public CalculatorTools Calculator { get; }

    public CashFlowTools CashFlow { get; }

    public DraftTools Drafts { get; }

    public ExpenseService ExpenseService { get; }
}
