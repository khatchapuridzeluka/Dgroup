using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Import;

internal record Register
{
    public required string SheetName { get; init; }
    public required IReadOnlyDictionary<(UnitType Type, int Number), RegisterRow> Units { get; init; }

    /// <summary>The total of the planned bank amounts as the sheet itself has it, and where.</summary>
    public decimal? BankPlanned { get; init; }
    public string? BankPlannedCell { get; init; }

    /// <summary>What has to go through the bank in all.</summary>
    public decimal? BankTarget { get; init; }
}
