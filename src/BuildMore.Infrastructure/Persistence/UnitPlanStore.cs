using BuildMore.Application.Interfaces;
using BuildMore.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace BuildMore.Infrastructure.Persistence;

public class UnitPlanStore(AppDbContext db) : IUnitPlanStore
{
    public Task<UnitPlan?> FindAsync(Guid unitId, CancellationToken cancellationToken = default)
    {
        return db.UnitPlans.FirstOrDefaultAsync(p => p.UnitId == unitId, cancellationToken);
    }

    public void Add(UnitPlan plan)
    {
        db.UnitPlans.Add(plan);
    }

    public void Remove(UnitPlan plan)
    {
        db.UnitPlans.Remove(plan);
    }
}
