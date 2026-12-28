using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Calculations;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class CalculationStore(AppDbContext db) : ICalculationStore
{
    public async Task<IReadOnlyList<Calculation>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.Calculations
            .Where(c => c.ProjectId == projectId)
            .OrderBy(c => c.Position)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Calculation?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Calculations.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await db.Calculations
            .IgnoreQueryFilters()
            .Where(c => c.ProjectId == projectId)
            .MaxAsync(c => (int?)c.Position, cancellationToken) ?? 0;
    }

    public void Add(Calculation calculation)
    {
        db.Calculations.Add(calculation);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
