namespace SilverMoon.Application.Contracts;

public record ExpenseListResponse
{
    public required IReadOnlyList<ExpenseResponse> Items { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }

    /// <summary>The totals of every expense that matches the filters, not only of this page.</summary>
    public required MoneyTotal Total { get; init; }
}
