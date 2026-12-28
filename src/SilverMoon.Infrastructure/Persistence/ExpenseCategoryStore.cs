using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Expenses;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class ExpenseCategoryStore(AppDbContext db) : IExpenseCategoryStore
{
    public async Task<IReadOnlyList<ExpenseCategory>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.ExpenseCategories
            .Where(c => c.ProjectId == projectId)
            .OrderBy(c => c.Position)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<ExpenseCategory?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.ExpenseCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.ExpenseCategories
            .IgnoreQueryFilters()
            .Where(c => c.ProjectId == projectId)
            .MaxAsync(c => (int?)c.Position, cancellationToken) ?? 0;
    }

    public void Add(ExpenseCategory category)
    {
        db.ExpenseCategories.Add(category);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
