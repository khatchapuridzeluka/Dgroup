using SilverMoon.Application.Models;

namespace SilverMoon.Application.Import;

internal record ImportedSales
{
    public required WorkbookSheet Sheet { get; init; }
    public Register? Register { get; init; }
    public required ImportedProject Project { get; init; }
    public required IReadOnlyList<ImportedUnit> Units { get; init; }

    /// <summary>The row the utility fees and the VAT amounts are added up in; null when there is none.</summary>
    public int? AccountingTotalsRow { get; init; }

    /// <summary>The total of the bank list, and how much of it has no name.</summary>
    public int? BankTotalRow { get; init; }
    public decimal BankWithoutName { get; init; }
    public ImportedCalculation? UtilityFund { get; init; }
}
