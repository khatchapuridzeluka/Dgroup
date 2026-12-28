namespace SilverMoon.Application.Contracts;

public record ReceivedMonth
{
    /// <summary>The first day of the month.</summary>
    public required DateOnly Month { get; init; }
    public required int Count { get; init; }
    public required decimal Amount { get; init; }
}
