using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Import;

public record ImportedFundingEntry
{
    public required FundingEntryType Type { get; init; }

    /// <summary>In dollars.</summary>
    public required decimal Amount { get; init; }
    public DateOnly? Date { get; init; }
    public string? Note { get; init; }
    public required string Source { get; init; }
}
