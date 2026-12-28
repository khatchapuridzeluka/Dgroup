namespace BuildMore.Application.Contracts;

public record DocumentResponse
{
    public required Guid Id { get; init; }
    public required Guid GroupId { get; init; }
    public required string Name { get; init; }
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
    public required long Size { get; init; }
    /// <summary>True for PDFs, pictures and plain text, which open in the browser; other files are downloaded.</summary>
    public required bool OpensInBrowser { get; init; }
    public Guid? UnitId { get; init; }
    /// <summary>The unit's label, for example "ბინა N8", when the document belongs to a unit.</summary>
    public string? UnitTitle { get; init; }
    public required DateTimeOffset UploadedAt { get; init; }
    public required string UploadedBy { get; init; }
}
