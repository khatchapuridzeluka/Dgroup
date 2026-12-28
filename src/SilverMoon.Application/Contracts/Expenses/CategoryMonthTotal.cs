namespace SilverMoon.Application.Contracts;

public record CategoryMonthTotal
{
    public required Guid CategoryId { get; init; }

    /// <summary>The first day of the month.</summary>
    public required DateOnly Month { get; init; }
    public required MoneyTotal Total { get; init; }
}
