namespace SilverMoon.Application.Import;

/// <summary>What the journal says about the sales: the units with the dates of their payments, and the lines that are not expenses.</summary>
internal record PaymentMatches
{
    public required IReadOnlyList<ImportedUnit> Units { get; init; }
    public required IReadOnlySet<JournalLine> NotExpenses { get; init; }

    /// <summary>Buyers' money among the other expenses, in dollars and in lari, and what they paid for the utilities in lari.</summary>
    public required decimal BuyersUsd { get; init; }
    public required decimal BuyersGel { get; init; }
    public required decimal UtilitiesGel { get; init; }
}
