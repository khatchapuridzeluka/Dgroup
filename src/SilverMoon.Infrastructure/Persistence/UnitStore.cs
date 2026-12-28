using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class UnitStore(AppDbContext db) : IUnitStore
{
    public async Task<IReadOnlyList<Unit>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var units = await db.Units.Where(u => u.ProjectId == projectId).ToListAsync(cancellationToken);
        return units.OrderBy(u => u.Type).ThenBy(u => u.Number).ToList();
    }

    public Task<Unit?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Units.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<bool> IsNumberTakenAsync(
        Guid projectId, UnitType type, int number, Guid exceptId, CancellationToken cancellationToken = default)
    {
        return db.Units.AnyAsync(u => u.ProjectId == projectId && u.Type == type && u.Number == number && u.Id != exceptId, cancellationToken);
    }

    public void Add(Unit unit)
    {
        db.Units.Add(unit);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
