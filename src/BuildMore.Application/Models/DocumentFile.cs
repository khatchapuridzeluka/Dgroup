namespace BuildMore.Application.Models;

/// <summary>A document's file as it is sent to the browser.</summary>
public record DocumentFile
{
    public required Stream Content { get; init; }
    public required string ContentType { get; init; }
    public required string FileName { get; init; }
    public required bool OpensInBrowser { get; init; }
}
