using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Contracts;

public record UnitResponse
{
    public required Guid Id { get; init; }
    public required UnitType Type { get; init; }
    public required int Number { get; init; }
    public int? Floor { get; init; }
    public decimal? Area { get; init; }

    /// <summary>The list price as it was entered.</summary>
    public decimal? ListPrice { get; init; }

    /// <summary>The deal's price once the unit is sold, the list price before that.</summary>
    public decimal? Price { get; init; }
    public decimal? PricePerM2 { get; init; }
    public required UnitStatus Status { get; init; }
    public string? Note { get; init; }
    public Guid? DealId { get; init; }
    public string? BuyerName { get; init; }
    public decimal? Remaining { get; init; }
    public int? PaidPercent { get; init; }
}
