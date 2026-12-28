using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Contracts;

public record UnitTypeSummary
{
    public required UnitType Type { get; init; }
    public required int Count { get; init; }
    public required decimal Area { get; init; }
    public required int Sold { get; init; }
    public required int Free { get; init; }
    public required int Reserved { get; init; }
    public required int Barter { get; init; }
    public required decimal SoldArea { get; init; }
    public required decimal SoldValue { get; init; }
    public required decimal FreeArea { get; init; }
    public required decimal FreeValue { get; init; }

    /// <summary>Dollars per square metre over the sold units; null when none is sold.</summary>
    public decimal? AveragePerM2 { get; init; }
}
