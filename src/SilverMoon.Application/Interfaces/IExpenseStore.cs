using SilverMoon.Application.Contracts;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Expenses;

namespace SilverMoon.Application.Interfaces;

public interface IExpenseStore
{
    /// <summary>
    /// One page of the expenses that match.
    /// Sorting by amount compares lari and dollars at the rate of their day; the given one is for days without any.
    /// </summary>
    Task<ExpensePage> GetPageAsync(Guid projectId, ExpenseQuery query, decimal usdRate, CancellationToken cancellationToken = default);

    /// <summary>Every expense that matches, in the query's order, without paging; for exports.</summary>
    Task<IReadOnlyList<Expense>> GetAllAsync(
        Guid projectId, ExpenseQuery query, decimal usdRate, CancellationToken cancellationToken = default);

    /// <summary>One total per day and currency, as in all the totals below.</summary>
    Task<IReadOnlyList<ExpenseTotal>> GetTotalsAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExpenseTotal>> GetCategoryTotalsAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);

    /// <summary>Totals per supplier; expenses without one are left out.</summary>
    Task<IReadOnlyList<ExpenseTotal>> GetSupplierTotalsAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);

    /// <summary>Totals per payer; expenses without one are left out.</summary>
    Task<IReadOnlyList<ExpenseTotal>> GetPayerTotalsAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);

    /// <summary>Totals per name and supplier.</summary>
    Task<IReadOnlyList<ExpenseTotal>> GetNameTotalsAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);

    /// <summary>The names used so far, most used first.</summary>
    Task<IReadOnlyList<ExpenseNameUse>> GetNamesAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetPaidByAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>How many expenses each category has; categories without any are left out.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountByCategoryAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>The category's expenses, deleted ones included, so none is left pointing at a category that is gone.</summary>
    Task<IReadOnlyList<Expense>> GetOfCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default);

    Task<Expense?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Expense>> FindAsync(Guid projectId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

    void Add(Expense expense);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
