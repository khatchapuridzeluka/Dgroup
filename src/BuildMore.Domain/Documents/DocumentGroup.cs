using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;

namespace BuildMore.Domain.Documents;

/// <summary>A group of documents the people of the project make themselves, for example "Construction plans" or "Contracts".</summary>
public class DocumentGroup : TrackedRecord
{
    public const int MaxNameLength = 80;

    private DocumentGroup()
    {
    }

    public DocumentGroup(Guid id, Guid projectId, int position, string name)
        : base(id, projectId)
    {
        Position = position;
        Rename(name);
    }

    public string Name { get; private set; } = null!;

    public int Position { get; private set; }

    public override RecordType RecordType => RecordType.DocumentGroup;

    public override string Title => Name;

    public void Rename(string name)
    {
        Name = name.Trim();
    }
}
