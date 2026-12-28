using BuildMore.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace BuildMore.Infrastructure.Documents;

/// <summary>Keeps each document's file in one folder, named by the document's ID, so no uploaded name ever becomes a path.</summary>
public class DiskDocumentFiles : IDocumentFiles
{
    private readonly string _folder;

    public DiskDocumentFiles(IOptions<DocumentFilesOptions> options, string contentRoot)
    {
        _folder = Path.GetFullPath(Path.Combine(contentRoot, options.Value.Folder));
    }

    public async Task SaveAsync(Guid documentId, Stream content, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_folder);
        var path = PathOf(documentId);
        var partial = path + ".partial";
        await using (var file = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        File.Move(partial, path, overwrite: true);
    }

    public Stream? OpenRead(Guid documentId)
    {
        var path = PathOf(documentId);
        return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true) : null;
    }

    private string PathOf(Guid documentId)
    {
        return Path.Combine(_folder, documentId.ToString("N"));
    }
}
