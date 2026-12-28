namespace SilverMoon.Application.Contracts;

public record FloorSummary
{
    /// <summary>Null for units without a floor, such as parking spots.</summary>
    public int? Floor { get; init; }
    public required int Count { get; init; }
    public required int Sold { get; init; }
    public required int Free { get; init; }
    public required decimal Area { get; init; }
    public required decimal SoldValue { get; init; }
    public required decimal FreeValue { get; init; }
    public decimal? AveragePerM2 { get; init; }
}
