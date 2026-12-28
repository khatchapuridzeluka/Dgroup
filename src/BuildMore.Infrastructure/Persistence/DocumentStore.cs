using BuildMore.Application.Interfaces;
using BuildMore.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace BuildMore.Infrastructure.Persistence;

public class DocumentStore(AppDbContext db) : IDocumentStore
{
    public async Task<IReadOnlyList<Document>> GetAllAsync(
        Guid projectId, Guid? groupId, Guid? unitId, string? search, CancellationToken cancellationToken = default)
    {
        var documents = Visible().AsNoTracking().Where(d => d.ProjectId == projectId);
        if (groupId is { } group)
        {
            documents = documents.Where(d => d.GroupId == group);
        }

        if (unitId is { } unit)
        {
            documents = documents.Where(d => d.UnitId == unit);
        }

        foreach (var word in (search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var pattern = $"%{word.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%";
            documents = documents.Where(d => EF.Functions.ILike(d.Name, pattern) || EF.Functions.ILike(d.FileName, pattern));
        }

        return await documents.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountByGroupAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.Documents
            .Where(d => d.ProjectId == projectId)
            .GroupBy(d => d.GroupId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
    }

    public Task<Document?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Visible().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public void Add(Document document)
    {
        db.Documents.Add(document);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Document> Visible()
    {
        return db.Documents.Where(d => db.DocumentGroups.Any(g => g.Id == d.GroupId));
    }
}
