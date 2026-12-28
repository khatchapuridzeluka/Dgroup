namespace SilverMoon.Application.Contracts;

public record ActivityListResponse
{
    /// <summary>Newest first.</summary>
    public required IReadOnlyList<ActivityEntryResponse> Entries { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required int Count { get; init; }
}
