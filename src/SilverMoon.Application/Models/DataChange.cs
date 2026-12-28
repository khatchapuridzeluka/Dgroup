using SilverMoon.Domain.Activity;

namespace SilverMoon.Application.Models;

/// <summary>What every open window is told after a save: which kinds of records changed, so it reloads only those.</summary>
public record DataChange
{
    public required Guid ProjectId { get; init; }
    public required IReadOnlyList<RecordType> RecordTypes { get; init; }

    /// <summary>The changed records, so a window can show which rows are new; only the first ones of a large change.</summary>
    public required IReadOnlyList<Guid> RecordIds { get; init; }
    public required ActivityAction Action { get; init; }
    public required RecordType RecordType { get; init; }

    /// <summary>The first changed record's title, for the notification.</summary>
    public required string Title { get; init; }
    public required int Count { get; init; }
    public required string By { get; init; }

    /// <summary>The window that made the change, so it does not notify itself.</summary>
    public string? ClientId { get; init; }
}
