using SilverMoon.Domain.Activity;

namespace SilverMoon.Domain.Common;

/// <summary>
/// What every record people can add, change and delete has: its project, who changed it last and when, and a soft delete,
/// so a deleted record can always be brought back.
/// </summary>
public abstract class TrackedRecord
{
    protected TrackedRecord()
    {
    }

    protected TrackedRecord(Guid id, Guid projectId)
    {
        Id = id;
        ProjectId = projectId;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public string CreatedBy { get; private set; } = "";

    public DateTimeOffset UpdatedAt { get; private set; }

    public string UpdatedBy { get; private set; } = "";

    public abstract RecordType RecordType { get; }

    /// <summary>The short text the activity log shows for this record, for example "ფანერა, ₾1,500".</summary>
    public abstract string Title { get; }

    public void Delete()
    {
        IsDeleted = true;
    }

    public void Restore()
    {
        IsDeleted = false;
    }

    /// <summary>Records who saved the record and when; the first stamp also sets who created it.</summary>
    public void Stamp(DateTimeOffset at, string by)
    {
        var moment = at.ToUniversalTime();
        if (CreatedAt == default)
        {
            CreatedAt = moment;
            CreatedBy = by;
        }

        UpdatedAt = moment;
        UpdatedBy = by;
    }
}
