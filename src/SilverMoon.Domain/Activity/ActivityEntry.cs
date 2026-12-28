namespace SilverMoon.Domain.Activity;

/// <summary>One line of the history: who did what to which record, and the old and new values. It is never edited or deleted.</summary>
public class ActivityEntry
{
    private ActivityEntry()
    {
    }

    public ActivityEntry(
        Guid id, Guid projectId, DateTimeOffset at, string by, ActivityAction action, RecordType recordType, Guid recordId, string title,
        IReadOnlyList<FieldChange> changes)
    {
        Id = id;
        ProjectId = projectId;
        At = at.ToUniversalTime();
        By = by;
        Action = action;
        RecordType = recordType;
        RecordId = recordId;
        Title = title;
        Changes = changes;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public DateTimeOffset At { get; private set; }

    public string By { get; private set; } = null!;

    public ActivityAction Action { get; private set; }

    public RecordType RecordType { get; private set; }

    public Guid RecordId { get; private set; }

    public string Title { get; private set; } = null!;

    public IReadOnlyList<FieldChange> Changes { get; private set; } = [];
}
