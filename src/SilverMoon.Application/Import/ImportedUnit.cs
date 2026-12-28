using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Import;

public record ImportedUnit
{
    public required UnitType Type { get; init; }
    public required int Number { get; init; }
    public int? Floor { get; init; }
    public decimal? Area { get; init; }
    public decimal? Price { get; init; }
    public ImportedDeal? Deal { get; init; }

    public string Label => Unit.Label(Type, Number);
}
