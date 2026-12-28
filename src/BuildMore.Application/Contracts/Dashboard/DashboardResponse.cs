namespace BuildMore.Application.Contracts;

public record DashboardResponse
{
    public required DealTotals Sales { get; init; }

    /// <summary>Every expense.</summary>
    public required MoneyTotal Spent { get; init; }

    /// <summary>Without the expenses of financing categories: interest and money returned to partners.</summary>
    public required MoneyTotal Costs { get; init; }
    public required IReadOnlyList<UnitTypeSummary> Units { get; init; }

    /// <summary>Every month from the first record to the last.</summary>
    public required IReadOnlyList<DashboardMonth> Months { get; init; }

    /// <summary>Largest first.</summary>
    public required IReadOnlyList<CategoryTotal> Categories { get; init; }
    public required IReadOnlyList<ExpenseResponse> LatestExpenses { get; init; }
}
