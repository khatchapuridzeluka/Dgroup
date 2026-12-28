using BuildMore.Application.Interfaces;
using BuildMore.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace BuildMore.Infrastructure.Persistence;

public class DocumentGroupStore(AppDbContext db) : IDocumentGroupStore
{
    public async Task<IReadOnlyList<DocumentGroup>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.DocumentGroups
            .Where(g => g.ProjectId == projectId)
            .OrderBy(g => g.Position)
            .ThenBy(g => g.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<DocumentGroup?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.DocumentGroups.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
    }

    public async Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.DocumentGroups
            .IgnoreQueryFilters()
            .Where(g => g.ProjectId == projectId)
            .MaxAsync(g => (int?)g.Position, cancellationToken) ?? 0;
    }

    public void Add(DocumentGroup group)
    {
        db.DocumentGroups.Add(group);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
