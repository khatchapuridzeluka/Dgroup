namespace SilverMoon.Application.Contracts;

public record PastedExpensesResponse
{
    public required IReadOnlyList<PastedExpense> Rows { get; init; }

    /// <summary>Numbers of the pasted rows that were left out because they have no name.</summary>
    public required IReadOnlyList<int> RowsWithoutName { get; init; }
    public required MoneyTotal Total { get; init; }
}
