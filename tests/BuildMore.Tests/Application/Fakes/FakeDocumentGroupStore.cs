using BuildMore.Application.Interfaces;
using BuildMore.Domain.Documents;

namespace BuildMore.Tests.Application.Fakes;

public class FakeDocumentGroupStore(FakeData data) : FakeStore(data), IDocumentGroupStore
{
    public Task<IReadOnlyList<DocumentGroup>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<DocumentGroup>>(
            Data.DocumentGroups.Where(g => g.ProjectId == projectId && !g.IsDeleted).OrderBy(g => g.Position).ToList());
    }

    public Task<DocumentGroup?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.DocumentGroups.Find(g => g.Id == id && !g.IsDeleted));
    }

    public Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.DocumentGroups.Where(g => g.ProjectId == projectId).Select(g => g.Position).DefaultIfEmpty().Max());
    }

    public void Add(DocumentGroup group)
    {
        Data.DocumentGroups.Add(group);
    }
}
