using BuildMore.Domain.Sales;

namespace BuildMore.Application.Interfaces;

/// <summary>The units' plan pictures; saved together with the units through <see cref="IUnitStore.SaveChangesAsync"/>.</summary>
public interface IUnitPlanStore
{
    Task<UnitPlan?> FindAsync(Guid unitId, CancellationToken cancellationToken = default);

    void Add(UnitPlan plan);

    void Remove(UnitPlan plan);
}
