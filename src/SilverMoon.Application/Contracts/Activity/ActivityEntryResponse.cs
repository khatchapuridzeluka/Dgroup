using SilverMoon.Domain.Activity;

namespace SilverMoon.Application.Contracts;

public record ActivityEntryResponse
{
    public required Guid Id { get; init; }
    public required DateTimeOffset At { get; init; }
    public required string By { get; init; }
    public required ActivityAction Action { get; init; }
    public required RecordType RecordType { get; init; }
    public required Guid RecordId { get; init; }
    public required string Title { get; init; }
    public required IReadOnlyList<FieldChange> Changes { get; init; }

    /// <summary>This line deleted the record and it is still deleted, so it can be brought back.</summary>
    public required bool CanRestore { get; init; }
}
