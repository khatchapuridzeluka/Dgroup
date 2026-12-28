using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Import;

public record ImportedFundingSource
{
    public required string Name { get; init; }
    public required FundingKind Kind { get; init; }
    public required IReadOnlyList<ImportedFundingEntry> Entries { get; init; }
}
