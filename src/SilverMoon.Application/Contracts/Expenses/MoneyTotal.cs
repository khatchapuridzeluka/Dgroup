namespace SilverMoon.Application.Contracts;

/// <summary>Lari and dollars kept apart, and both together, each amount at the official rate of its day.</summary>
public record MoneyTotal
{
    public required int Count { get; init; }
    public required decimal Gel { get; init; }
    public required decimal Usd { get; init; }
    public required decimal AllInUsd { get; init; }
    public required decimal AllInGel { get; init; }
}
