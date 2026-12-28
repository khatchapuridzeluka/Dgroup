namespace SilverMoon.Application.Contracts;

public record ExpenseSummaryResponse
{
    public required MoneyTotal Total { get; init; }

    /// <summary>The total spread over all its months.</summary>
    public required MoneyTotal MonthAverage { get; init; }

    /// <summary>Every month from the first expense to the last, months without any included.</summary>
    public required IReadOnlyList<MonthTotal> Months { get; init; }

    /// <summary>For the same months, what was spent from the first one up to the end of each.</summary>
    public required IReadOnlyList<MonthTotal> RunningTotals { get; init; }

    /// <summary>Largest first.</summary>
    public required IReadOnlyList<CategoryTotal> Categories { get; init; }

    /// <summary>Each category in each month it has expenses in.</summary>
    public required IReadOnlyList<CategoryMonthTotal> CategoryMonths { get; init; }

    /// <summary>The companies, workers and details with the largest totals.</summary>
    public required IReadOnlyList<SupplierTotal> Suppliers { get; init; }

    /// <summary>The expense names with the largest totals.</summary>
    public required IReadOnlyList<NameTotal> Names { get; init; }

    /// <summary>Who paid, largest first; expenses without a payer are left out.</summary>
    public required IReadOnlyList<PayerTotal> Payers { get; init; }

    public required MoneyTotal Construction { get; init; }

    /// <summary>What is not a construction expense.</summary>
    public required MoneyTotal Other { get; init; }

    /// <summary>The largest single expenses.</summary>
    public required IReadOnlyList<ExpenseResponse> Largest { get; init; }
}
