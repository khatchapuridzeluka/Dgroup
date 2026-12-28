using BuildMore.Application.Interfaces;

namespace BuildMore.Tests.Application.Fakes;

public class FakeDocumentFiles : IDocumentFiles
{
    public Dictionary<Guid, byte[]> Files { get; } = [];

    public async Task SaveAsync(Guid documentId, Stream content, CancellationToken cancellationToken = default)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        Files[documentId] = copy.ToArray();
    }

    public Stream? OpenRead(Guid documentId)
    {
        return Files.TryGetValue(documentId, out var file) ? new MemoryStream(file) : null;
    }
}
