namespace BuildMore.Application.Interfaces;

/// <summary>Where the documents' files are kept, each under its document's ID. A file is never changed once it is kept.</summary>
public interface IDocumentFiles
{
    Task SaveAsync(Guid documentId, Stream content, CancellationToken cancellationToken = default);

    /// <summary>The file to read, or null when it is not there.</summary>
    Stream? OpenRead(Guid documentId);
}
