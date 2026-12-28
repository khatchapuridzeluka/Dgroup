using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Funding;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class FundingStore(AppDbContext db) : IFundingStore
{
    public async Task<IReadOnlyList<FundingSource>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.FundingSources
            .Include(s => s.Entries)
            .Where(s => s.ProjectId == projectId)
            .OrderBy(s => s.Position)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<FundingSource?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.FundingSources.Include(s => s.Entries).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public Task<FundingEntry?> FindEntryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.FundingEntries.Include(e => e.Source).FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.FundingSources
            .IgnoreQueryFilters()
            .Where(s => s.ProjectId == projectId)
            .MaxAsync(s => (int?)s.Position, cancellationToken) ?? 0;
    }

    public void Add(FundingSource source)
    {
        db.FundingSources.Add(source);
    }

    public void Add(FundingEntry entry)
    {
        db.FundingEntries.Add(entry);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
