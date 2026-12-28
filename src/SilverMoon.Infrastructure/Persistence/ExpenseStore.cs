using System.Globalization;
using System.Linq.Expressions;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class ExpenseStore(AppDbContext db) : IExpenseStore
{
    public async Task<ExpensePage> GetPageAsync(
        Guid projectId, ExpenseQuery query, decimal usdRate, CancellationToken cancellationToken = default)
    {
        var matching = Matching(projectId, query);
        return new ExpensePage
        {
            Items = await Ordered(matching, query, usdRate)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken),
            Count = await matching.CountAsync(cancellationToken),
        };
    }

    public async Task<IReadOnlyList<Expense>> GetAllAsync(
        Guid projectId, ExpenseQuery query, decimal usdRate, CancellationToken cancellationToken = default)
    {
        return await Ordered(Matching(projectId, query), query, usdRate).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseTotal>> GetTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return await Matching(projectId, query)
            .GroupBy(e => new { e.Date, e.Currency })
            .Select(g => new ExpenseTotal { Date = g.Key.Date, Currency = g.Key.Currency, Count = g.Count(), Amount = g.Sum(e => e.Amount) })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseTotal>> GetCategoryTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return await Matching(projectId, query)
            .GroupBy(e => new { e.Date, e.CategoryId, e.Currency })
            .Select(g => new ExpenseTotal
            {
                Date = g.Key.Date, Currency = g.Key.Currency, Count = g.Count(), Amount = g.Sum(e => e.Amount), CategoryId = g.Key.CategoryId,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseTotal>> GetSupplierTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return await Matching(projectId, query)
            .Where(e => e.Supplier != null)
            .GroupBy(e => new { e.Date, e.Supplier, e.Currency })
            .Select(g => new ExpenseTotal
            {
                Date = g.Key.Date, Currency = g.Key.Currency, Count = g.Count(), Amount = g.Sum(e => e.Amount), Supplier = g.Key.Supplier,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseTotal>> GetPayerTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return await Matching(projectId, query)
            .Where(e => e.PaidBy != null)
            .GroupBy(e => new { e.Date, e.PaidBy, e.Currency })
            .Select(g => new ExpenseTotal
            {
                Date = g.Key.Date, Currency = g.Key.Currency, Count = g.Count(), Amount = g.Sum(e => e.Amount), PaidBy = g.Key.PaidBy,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseTotal>> GetNameTotalsAsync(
        Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        return await Matching(projectId, query)
            .GroupBy(e => new { e.Date, e.Name, e.Supplier, e.Currency })
            .Select(g => new ExpenseTotal
            {
                Date = g.Key.Date, Currency = g.Key.Currency, Count = g.Count(), Amount = g.Sum(e => e.Amount),
                Name = g.Key.Name, Supplier = g.Key.Supplier,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseNameUse>> GetNamesAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var uses = await db.Expenses
            .Where(e => e.ProjectId == projectId)
            .GroupBy(e => new { e.Name, e.CategoryId, e.Currency, e.IsConstruction })
            .Select(g => new { g.Key.Name, g.Key.CategoryId, g.Key.Currency, g.Key.IsConstruction, Count = g.Count(), Last = g.Max(e => e.Date) })
            .ToListAsync(cancellationToken);
        return uses
            .GroupBy(u => u.Name)
            .Select(g =>
            {
                var newest = g.OrderByDescending(u => u.Last).ThenByDescending(u => u.Count).First();
                return new ExpenseNameUse
                {
                    Name = g.Key,
                    Count = g.Sum(u => u.Count),
                    CategoryId = newest.CategoryId,
                    Currency = newest.Currency,
                    IsConstruction = newest.IsConstruction,
                };
            })
            .OrderByDescending(n => n.Count)
            .ThenBy(n => n.Name, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<IReadOnlyList<string>> GetPaidByAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.Expenses
            .Where(e => e.ProjectId == projectId && e.PaidBy != null)
            .GroupBy(e => e.PaidBy!)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountByCategoryAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.Expenses
            .Where(e => e.ProjectId == projectId)
            .GroupBy(e => e.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
    }

    public async Task<IReadOnlyList<Expense>> GetOfCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        return await db.Expenses.IgnoreQueryFilters().Where(e => e.CategoryId == categoryId).ToListAsync(cancellationToken);
    }

    public Task<Expense?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Expenses.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Expense>> FindAsync(
        Guid projectId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        return await db.Expenses.Where(e => e.ProjectId == projectId && ids.Contains(e.Id)).ToListAsync(cancellationToken);
    }

    public void Add(Expense expense)
    {
        db.Expenses.Add(expense);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Expenses of one day keep the order they were entered in, because ids are made in that order.</summary>
    private IOrderedQueryable<Expense> Ordered(IQueryable<Expense> expenses, ExpenseQuery query, decimal usdRate)
    {
        Expression<Func<Expense, decimal>> inGel = e => e.Currency == Currency.USD
            ? e.Amount * (db.ExchangeRates
                .Where(r => r.Date <= e.Date)
                .OrderByDescending(r => r.Date)
                .Select(r => (decimal?)r.UsdRate)
                .FirstOrDefault() ?? usdRate)
            : e.Amount;
        return (query.Sort, query.Ascending) switch
        {
            (ExpenseSort.Name, true) => expenses.OrderBy(e => e.Name).ThenByDescending(e => e.Date).ThenByDescending(e => e.Id),
            (ExpenseSort.Name, false) => expenses.OrderByDescending(e => e.Name).ThenByDescending(e => e.Date).ThenByDescending(e => e.Id),
            (ExpenseSort.Amount, true) => expenses.OrderBy(inGel).ThenByDescending(e => e.Date).ThenByDescending(e => e.Id),
            (ExpenseSort.Amount, false) => expenses.OrderByDescending(inGel).ThenByDescending(e => e.Date).ThenByDescending(e => e.Id),
            (_, true) => expenses.OrderBy(e => e.Date).ThenBy(e => e.Id),
            _ => expenses.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id),
        };
    }

    private static string Pattern(string word)
    {
        var escaped = word.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
        return $"%{escaped}%";
    }

    private IQueryable<Expense> Matching(Guid projectId, ExpenseQuery query)
    {
        var expenses = db.Expenses.AsNoTracking().Where(e => e.ProjectId == projectId);
        foreach (var word in (query.Search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var pattern = Pattern(word);
            decimal? amount = decimal.TryParse(word.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
                ? number
                : null;
            expenses = expenses.Where(e => EF.Functions.ILike(e.Name, pattern)
                || EF.Functions.ILike(e.Supplier!, pattern)
                || EF.Functions.ILike(e.PaidBy!, pattern)
                || EF.Functions.ILike(e.Note!, pattern)
                || e.Amount == amount);
        }

        if (query.CategoryId is { } categoryId)
        {
            expenses = expenses.Where(e => e.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(query.Supplier))
        {
            expenses = expenses.Where(e => e.Supplier == query.Supplier);
        }

        if (query.From is { } from)
        {
            expenses = expenses.Where(e => e.Date >= from);
        }

        if (query.To is { } to)
        {
            expenses = expenses.Where(e => e.Date <= to);
        }

        if (query.Currency is { } currency)
        {
            expenses = expenses.Where(e => e.Currency == currency);
        }

        if (query.IsConstruction is { } construction)
        {
            expenses = expenses.Where(e => e.IsConstruction == construction);
        }

        if (query.WithoutAmount is { } withoutAmount)
        {
            expenses = expenses.Where(e => e.Amount == 0 == withoutAmount);
        }

        return expenses;
    }
}
