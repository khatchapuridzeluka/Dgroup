namespace SilverMoon.Application.Contracts;

public record FundingOverviewResponse
{
    public required IReadOnlyList<FundingSourceResponse> Sources { get; init; }

    /// <summary>In dollars, like every total here.</summary>
    public required decimal Contributed { get; init; }
    public required decimal Returned { get; init; }
    public required decimal Balance { get; init; }
    public required decimal Interest { get; init; }
}
