using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Budget;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class BudgetStore(AppDbContext db) : IBudgetStore
{
    public async Task<IReadOnlyList<BudgetItem>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.BudgetItems
            .Where(b => b.ProjectId == projectId)
            .OrderBy(b => b.Position)
            .ThenBy(b => b.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<BudgetItem?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.BudgetItems.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.BudgetItems
            .IgnoreQueryFilters()
            .Where(b => b.ProjectId == projectId)
            .MaxAsync(b => (int?)b.Position, cancellationToken) ?? 0;
    }

    public void Add(BudgetItem item)
    {
        db.BudgetItems.Add(item);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
