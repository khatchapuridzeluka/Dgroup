using BuildMore.Application.Interfaces;
using BuildMore.Domain.Documents;

namespace BuildMore.Tests.Application.Fakes;

public class FakeDocumentStore(FakeData data) : FakeStore(data), IDocumentStore
{
    public Task<IReadOnlyList<Document>> GetAllAsync(
        Guid projectId, Guid? groupId, Guid? unitId, string? search, CancellationToken cancellationToken = default)
    {
        var words = (search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Task.FromResult<IReadOnlyList<Document>>(Visible()
            .Where(d => d.ProjectId == projectId && (groupId is null || d.GroupId == groupId) && (unitId is null || d.UnitId == unitId))
            .Where(d => words.All(w => d.Name.Contains(w, StringComparison.OrdinalIgnoreCase) || d.FileName.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .Reverse()
            .ToList());
    }

    public Task<IReadOnlyDictionary<Guid, int>> CountByGroupAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyDictionary<Guid, int>>(Data.Documents
            .Where(d => d.ProjectId == projectId && !d.IsDeleted)
            .GroupBy(d => d.GroupId)
            .ToDictionary(g => g.Key, g => g.Count()));
    }

    public Task<Document?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Visible().FirstOrDefault(d => d.Id == id));
    }

    public void Add(Document document)
    {
        Data.Documents.Add(document);
    }

    private IEnumerable<Document> Visible()
    {
        return Data.Documents.Where(d => !d.IsDeleted && Data.DocumentGroups.Any(g => g.Id == d.GroupId && !g.IsDeleted));
    }
}
