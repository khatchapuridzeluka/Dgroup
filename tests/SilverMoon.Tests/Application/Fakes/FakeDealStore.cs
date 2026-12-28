using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeDealStore(FakeData data) : FakeStore(data), IDealStore
{
    public Task<IReadOnlyList<Deal>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Deal>>(Data.Deals.Where(d => d.ProjectId == projectId && !d.IsDeleted).ToList());
    }

    public Task<Deal?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Deals.Find(d => d.Id == id && !d.IsDeleted));
    }

    public Task<Deal?> FindByUnitAsync(Guid unitId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Deals.Find(d => d.UnitId == unitId && !d.IsDeleted));
    }

    public Task<Payment?> FindPaymentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Payments.Find(p => p.Id == id && !p.IsDeleted));
    }

    public void Add(Deal deal)
    {
        Data.Link(deal);
    }

    public void Add(Payment payment)
    {
        Data.Link(payment);
    }
}
