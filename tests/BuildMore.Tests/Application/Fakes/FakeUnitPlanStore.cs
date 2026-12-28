using BuildMore.Application.Interfaces;
using BuildMore.Domain.Sales;

namespace BuildMore.Tests.Application.Fakes;

public class FakeUnitPlanStore(FakeData data) : IUnitPlanStore
{
    public Task<UnitPlan?> FindAsync(Guid unitId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(data.Plans.Find(p => p.UnitId == unitId));
    }

    public void Add(UnitPlan plan)
    {
        data.Plans.Add(plan);
    }

    public void Remove(UnitPlan plan)
    {
        data.Plans.Remove(plan);
    }
}
