namespace SilverMoon.Application.Contracts;

public record UnitListResponse
{
    public required IReadOnlyList<UnitResponse> Units { get; init; }

    /// <summary>One row per type of unit the project has.</summary>
    public required IReadOnlyList<UnitTypeSummary> Types { get; init; }

    /// <summary>One row per floor, top floor first.</summary>
    public required IReadOnlyList<FloorSummary> Floors { get; init; }
}
