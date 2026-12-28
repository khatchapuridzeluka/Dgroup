namespace SilverMoon.Application.Contracts;

public record DashboardMonth
{
    /// <summary>The first day of the month.</summary>
    public required DateOnly Month { get; init; }
    public required MoneyTotal Spent { get; init; }

    /// <summary>Dollars received from buyers that month; payments without a date are in no month.</summary>
    public required decimal Received { get; init; }
}
