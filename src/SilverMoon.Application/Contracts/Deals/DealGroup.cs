namespace SilverMoon.Application.Contracts;

/// <summary>Sales that have something in common.</summary>
public record DealGroup
{
    /// <summary>The lowest paid percentage of the group, when it is one; 100 is paid in full.</summary>
    public int? FromPercent { get; init; }
    public required int Count { get; init; }
    public required decimal Price { get; init; }
    public required decimal Paid { get; init; }
    public required decimal Remaining { get; init; }
}
