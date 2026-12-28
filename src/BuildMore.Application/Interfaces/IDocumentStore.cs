using BuildMore.Domain.Documents;

namespace BuildMore.Application.Interfaces;

public interface IDocumentStore
{
    /// <summary>The project's documents not deleted and in a group not deleted, newest first; each filter is used when it is given.</summary>
    Task<IReadOnlyList<Document>> GetAllAsync(
        Guid projectId, Guid? groupId, Guid? unitId, string? search, CancellationToken cancellationToken = default);

    /// <summary>How many documents each group of the project has.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountByGroupAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>A document that is not deleted and whose group is not deleted.</summary>
    Task<Document?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(Document document);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
