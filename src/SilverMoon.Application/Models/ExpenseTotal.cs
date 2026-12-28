using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Models;

/// <summary>
/// What the expenses of one day and currency add up to, for one category, name or supplier when the total is grouped by it.
/// The day is kept because it decides the exchange rate.
/// </summary>
public record ExpenseTotal
{
    public required DateOnly Date { get; init; }
    public required Currency Currency { get; init; }
    public required int Count { get; init; }
    public required decimal Amount { get; init; }
    public Guid? CategoryId { get; init; }
    public string? Name { get; init; }
    public string? Supplier { get; init; }

    public string? PaidBy { get; init; }
}
