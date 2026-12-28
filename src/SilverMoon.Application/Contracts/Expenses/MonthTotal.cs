namespace SilverMoon.Application.Contracts;

public record MonthTotal
{
    /// <summary>The first day of the month.</summary>
    public required DateOnly Month { get; init; }
    public required MoneyTotal Total { get; init; }
}
