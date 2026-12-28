using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;

namespace SilverMoon.Tests.Application.Fakes;

/// <summary>Knows the filters by category, dates, kind and amount; the others need the database and are checked against it.</summary>
public class FakeExpenseStore(FakeData data) : FakeStore(data), IExpenseStore
{
    public Task<ExpensePage> GetPageAsync(Guid projectId, ExpenseQuery query, decimal usdRate, CancellationToken cancellationToken = default)
    {
        var matching = (query.Sort == ExpenseSort.Amount
                ? Matching(projectId, query).OrderByDescending(e => InGel(e, usdRate))
                : Matching(projectId, query).OrderByDescending(e => e.Date))
            .ThenByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .ToList();
        return Task.FromResult(new ExpensePage
        {
            Items = matching.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList(),
            Count = matching.Count,
        });
    }

    public Task<IReadOnlyList<Expense>> GetAllAsync(
        Guid projectId, ExpenseQuery query, decimal usdRate, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Expense>>(Matching(projectId, query).ToList());
    }

    public Task<IReadOnlyList<ExpenseTotal>> GetTotalsAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return Totals(projectId, query, e => (e.Date, e.Currency), (g, total) => total);
    }

    public Task<IReadOnlyList<ExpenseTotal>> GetCategoryTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return Totals(projectId, query, e => (e.Date, e.Currency, e.CategoryId), (g, total) => total with { CategoryId = g.CategoryId });
    }

    public Task<IReadOnlyList<ExpenseTotal>> GetSupplierTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return Totals(projectId, query, e => (e.Date, e.Currency, e.Supplier), (g, total) => total with { Supplier = g.Supplier },
            e => e.Supplier is not null);
    }

    public Task<IReadOnlyList<ExpenseTotal>> GetPayerTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return Totals(projectId, query, e => (e.Date, e.Currency, e.PaidBy), (g, total) => total with { PaidBy = g.PaidBy },
            e => e.PaidBy is not null);
    }

    public Task<IReadOnlyList<ExpenseTotal>> GetNameTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return Totals(projectId, query, e => (e.Date, e.Currency, e.Name, e.Supplier),
            (g, total) => total with { Name = g.Name, Supplier = g.Supplier });
    }

    public Task<IReadOnlyList<ExpenseNameUse>> GetNamesAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ExpenseNameUse>>(Matching(projectId, new ExpenseQuery())
            .GroupBy(e => e.Name)
            .Select(g =>
            {
                var newest = g.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id).First();
                return new ExpenseNameUse
                {
                    Name = g.Key,
                    Count = g.Count(),
                    CategoryId = newest.CategoryId,
                    Currency = newest.Currency,
                    IsConstruction = newest.IsConstruction,
                };
            })
            .OrderByDescending(n => n.Count)
            .ToList());
    }

    public Task<IReadOnlyList<string>> GetPaidByAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<string>>(
            Matching(projectId, new ExpenseQuery()).Select(e => e.PaidBy).OfType<string>().Distinct().ToList());
    }

    public Task<IReadOnlyDictionary<Guid, int>> CountByCategoryAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyDictionary<Guid, int>>(
            Matching(projectId, new ExpenseQuery()).GroupBy(e => e.CategoryId).ToDictionary(g => g.Key, g => g.Count()));
    }

    public Task<IReadOnlyList<Expense>> GetOfCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Expense>>(Data.Expenses.Where(e => e.CategoryId == categoryId).ToList());
    }

    public Task<Expense?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Expenses.Find(e => e.Id == id && !e.IsDeleted));
    }

    public Task<IReadOnlyList<Expense>> FindAsync(Guid projectId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Expense>>(
            Data.Expenses.Where(e => e.ProjectId == projectId && !e.IsDeleted && ids.Contains(e.Id)).ToList());
    }

    public void Add(Expense expense)
    {
        Data.Expenses.Add(expense);
    }

    private Task<IReadOnlyList<ExpenseTotal>> Totals<TKey>(
        Guid projectId, ExpenseQuery query, Func<Expense, TKey> key, Func<TKey, ExpenseTotal, ExpenseTotal> describe,
        Func<Expense, bool>? where = null)
    {
        return Task.FromResult<IReadOnlyList<ExpenseTotal>>(Matching(projectId, query)
            .Where(where ?? (_ => true))
            .GroupBy(key)
            .Select(g => describe(g.Key, new ExpenseTotal
            {
                Date = g.First().Date, Currency = g.First().Currency, Count = g.Count(), Amount = g.Sum(e => e.Amount),
            }))
            .ToList());
    }

    private IEnumerable<Expense> Matching(Guid projectId, ExpenseQuery query)
    {
        return Data.Expenses.Where(e => e.ProjectId == projectId && !e.IsDeleted
            && (query.CategoryId is null || e.CategoryId == query.CategoryId)
            && (query.From is null || e.Date >= query.From)
            && (query.To is null || e.Date <= query.To)
            && (query.IsConstruction is null || e.IsConstruction == query.IsConstruction)
            && (query.WithoutAmount is null || e.Amount == 0 == query.WithoutAmount));
    }

    private decimal InGel(Expense expense, decimal usdRate)
    {
        var rate = Data.Rates.Where(r => r.Date <= expense.Date).OrderByDescending(r => r.Date).Select(r => (decimal?)r.UsdRate).FirstOrDefault();
        return expense.Currency == Currency.USD ? expense.Amount * (rate ?? usdRate) : expense.Amount;
    }
}
