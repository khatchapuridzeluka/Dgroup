namespace BuildMore.Domain.Documents;

/// <summary>A kind of file that may be kept: how the browser is told what it is, and whether it may open in the page.</summary>
public record DocumentKind
{
    public required string ContentType { get; init; }
    public required bool OpensInBrowser { get; init; }
}
