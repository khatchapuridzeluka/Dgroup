namespace SilverMoon.Application.Contracts;

public record DealListResponse
{
    public required IReadOnlyList<DealResponse> Deals { get; init; }
    public required DealTotals Totals { get; init; }
}
