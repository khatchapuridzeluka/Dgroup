namespace SilverMoon.Application.Contracts;

/// <summary>The units of one type, seen by price, floor and size. Money is in dollars.</summary>
public record UnitAnalyticsResponse
{
    /// <summary>Every unit of the type together.</summary>
    public required UnitGroup All { get; init; }

    /// <summary>The cheapest and the dearest square metre sold.</summary>
    public decimal? LowestSoldPerM2 { get; init; }
    public decimal? HighestSoldPerM2 { get; init; }

    /// <summary>What the buyers of the sold units have paid.</summary>
    public required decimal Received { get; init; }

    /// <summary>What they still owe.</summary>
    public required decimal Remaining { get; init; }

    /// <summary>What the free units would bring at their list price.</summary>
    public required decimal FreeValue { get; init; }

    /// <summary>Top floor first; units without a floor are left out.</summary>
    public required IReadOnlyList<UnitGroup> Floors { get; init; }

    /// <summary>Smallest first; ranges without units and units without an area are left out.</summary>
    public required IReadOnlyList<UnitGroup> Sizes { get; init; }
}
