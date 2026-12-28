using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;

namespace BuildMore.Domain.Documents;

/// <summary>A file kept in a group: its name, what kind of file it is and, if it belongs to one, the unit. The file itself is kept outside the database.</summary>
public class Document : TrackedRecord
{
    public const int MaxNameLength = 200;
    public const int MaxFileNameLength = 255;
    public const int MaxContentTypeLength = 100;

    private Document()
    {
    }

    public Document(Guid id, Guid projectId, Guid groupId, string fileName, string contentType, long size, Guid? unitId)
        : base(id, projectId)
    {
        FileName = fileName.Trim();
        ContentType = contentType;
        Size = size;
        Edit(DocumentKinds.NameOf(FileName), groupId, unitId);
    }

    public Guid GroupId { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>The file's name as it was uploaded; a download gets this name.</summary>
    public string FileName { get; private set; } = null!;

    public string ContentType { get; private set; } = null!;

    public long Size { get; private set; }

    public Guid? UnitId { get; private set; }

    public override RecordType RecordType => RecordType.Document;

    public override string Title => Name;

    public void Edit(string name, Guid groupId, Guid? unitId)
    {
        Name = name.Trim();
        GroupId = groupId;
        UnitId = unitId;
    }
}
