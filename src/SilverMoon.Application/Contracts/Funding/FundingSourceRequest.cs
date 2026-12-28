using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Contracts;

public record FundingSourceRequest
{
    public required string Name { get; init; }
    public required FundingKind Kind { get; init; }
    public decimal? SharePercent { get; init; }
    public decimal? InterestRate { get; init; }
    public string? Note { get; init; }
}
