using BuildMore.Domain.Documents;

namespace BuildMore.Application.Interfaces;

public interface IDocumentGroupStore
{
    /// <summary>The project's groups not deleted, in the order they were made.</summary>
    Task<IReadOnlyList<DocumentGroup>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<DocumentGroup?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The highest position used so far, deleted groups included (0 when there are none).</summary>
    Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default);

    void Add(DocumentGroup group);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
