using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Services;

public class DashboardService : IDashboardService
{
    private const int LatestCount = 8;

    private readonly IProjectStore _projects;
    private readonly IUnitStore _units;
    private readonly IDealStore _deals;
    private readonly IExpenseStore _expenses;
    private readonly IExpenseCategoryStore _categories;
    private readonly IExchangeRateStore _rates;

    public DashboardService(
        IProjectStore projects, IUnitStore units, IDealStore deals, IExpenseStore expenses, IExpenseCategoryStore categories,
        IExchangeRateStore rates)
    {
        _projects = projects;
        _units = units;
        _deals = deals;
        _expenses = expenses;
        _categories = categories;
        _rates = rates;
    }

    public async Task<DashboardResponse> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var everything = new ExpenseQuery { PageSize = LatestCount };
        var deals = await _deals.GetAllAsync(projectId, cancellationToken);
        var units = UnitFigures.List(await _units.GetAllAsync(projectId, cancellationToken), deals);
        var months = MoneyTotals.Months(await _expenses.GetTotalsAsync(projectId, everything, cancellationToken), rates);
        var categoryTotals = await _expenses.GetCategoryTotalsAsync(projectId, everything, cancellationToken);
        var financing = (await _categories.GetAllAsync(projectId, cancellationToken))
            .Where(c => c.Kind == CategoryKind.Financing)
            .Select(c => c.Id)
            .ToHashSet();
        var latest = await _expenses.GetPageAsync(projectId, everything, rates.Latest, cancellationToken);

        return new DashboardResponse
        {
            Sales = DealFigures.Totals(deals, project),
            Spent = MoneyTotals.Of(categoryTotals, rates),
            Costs = MoneyTotals.Of(categoryTotals.Where(t => !financing.Contains(t.CategoryId!.Value)), rates),
            Units = UnitFigures.Types(units),
            Months = Months(months, deals, rates),
            Categories = MoneyTotals.Categories(categoryTotals, rates),
            LatestExpenses = latest.Items.Select(ExpenseService.ToResponse).ToList(),
        };
    }

    private static IReadOnlyList<DashboardMonth> Months(IReadOnlyList<MonthTotal> spent, IReadOnlyList<Deal> deals, UsdRates rates)
    {
        var received = deals
            .SelectMany(d => d.Payments)
            .Where(p => !p.IsDeleted && p.Date is not null)
            .GroupBy(p => MoneyTotals.MonthOf(p.Date!.Value))
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var all = spent.Select(m => m.Month).Concat(received.Keys).ToList();
        if (all.Count == 0)
        {
            return [];
        }

        var byMonth = spent.ToDictionary(m => m.Month, m => m.Total);
        return MoneyTotals.MonthRange(all.Min(), all.Max())
            .Select(month => new DashboardMonth
            {
                Month = month,
                Spent = byMonth.GetValueOrDefault(month) ?? MoneyTotals.Of([], rates),
                Received = received.GetValueOrDefault(month),
            })
            .ToList();
    }
}
