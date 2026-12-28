namespace BuildMore.Application.Models;

/// <summary>A file being uploaded into a group.</summary>
public record DocumentUpload
{
    public required Guid GroupId { get; init; }
    public Guid? UnitId { get; init; }
    public required string FileName { get; init; }
    public required long Size { get; init; }
    public required Stream Content { get; init; }
}
