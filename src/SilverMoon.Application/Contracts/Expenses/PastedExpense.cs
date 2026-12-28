namespace SilverMoon.Application.Contracts;

/// <summary>One pasted row as it would be saved. A row without an amount cannot be.</summary>
public record PastedExpense
{
    /// <summary>The row's number in the pasted text, from 1.</summary>
    public required int Row { get; init; }
    public required ExpenseRequest Expense { get; init; }

    /// <summary>The row names a buyer or an apartment, so it looks like money received and is left out unless it is chosen.</summary>
    public required bool LooksLikePayment { get; init; }
}
