using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Contracts;

public record UnitRequest
{
    public required UnitType Type { get; init; }
    public required int Number { get; init; }
    public int? Floor { get; init; }

    /// <summary>Square metres.</summary>
    public decimal? Area { get; init; }

    /// <summary>The list price in dollars.</summary>
    public decimal? Price { get; init; }
    public string? Note { get; init; }
}
