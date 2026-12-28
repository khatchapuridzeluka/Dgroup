using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Contracts;

/// <summary>Sets the list price of the free units from a price per square metre; sold units never change.</summary>
public record RepriceRequest
{
    public required UnitType Type { get; init; }

    /// <summary>Only this floor; every floor when left out.</summary>
    public int? Floor { get; init; }
    public required decimal PricePerM2 { get; init; }

    /// <summary>True only counts what would change, without saving it.</summary>
    public required bool Preview { get; init; }
}
