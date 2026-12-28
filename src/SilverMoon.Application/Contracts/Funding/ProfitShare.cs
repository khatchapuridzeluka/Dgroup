namespace SilverMoon.Application.Contracts;

public record ProfitShare
{
    public required Guid SourceId { get; init; }
    public required string Name { get; init; }
    public required decimal Percent { get; init; }
    public required decimal Amount { get; init; }
    public required decimal PlannedAmount { get; init; }
}
