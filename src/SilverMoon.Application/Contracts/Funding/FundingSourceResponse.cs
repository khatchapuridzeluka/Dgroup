using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Contracts;

public record FundingSourceResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required FundingKind Kind { get; init; }
    public decimal? SharePercent { get; init; }
    public decimal? InterestRate { get; init; }
    public string? Note { get; init; }

    /// <summary>The totals are in dollars at the project's rate.</summary>
    public required decimal Contributed { get; init; }
    public required decimal Returned { get; init; }
    public required decimal Balance { get; init; }
    public required decimal Interest { get; init; }
    public required IReadOnlyList<FundingEntryResponse> Entries { get; init; }
}
