using SilverMoon.Domain.Expenses;

namespace SilverMoon.Application.Models;

public record ExpensePage
{
    public required IReadOnlyList<Expense> Items { get; init; }
    public required int Count { get; init; }
}
