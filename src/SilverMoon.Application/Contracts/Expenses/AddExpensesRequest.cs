namespace SilverMoon.Application.Contracts;

public record AddExpensesRequest
{
    public required IReadOnlyList<ExpenseRequest> Expenses { get; init; }
}
