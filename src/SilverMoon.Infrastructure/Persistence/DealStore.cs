using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class DealStore(AppDbContext db) : IDealStore
{
    public async Task<IReadOnlyList<Deal>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var deals = await Complete().Where(d => d.ProjectId == projectId).ToListAsync(cancellationToken);
        return deals.OrderBy(d => d.Unit!.Type).ThenBy(d => d.Unit!.Number).ToList();
    }

    public Task<Deal?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Complete().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public Task<Deal?> FindByUnitAsync(Guid unitId, CancellationToken cancellationToken = default)
    {
        return Complete().FirstOrDefaultAsync(d => d.UnitId == unitId, cancellationToken);
    }

    public Task<Payment?> FindPaymentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Payments.Include(p => p.Deal).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public void Add(Deal deal)
    {
        db.Deals.Add(deal);
    }

    public void Add(Payment payment)
    {
        db.Payments.Add(payment);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Deal> Complete()
    {
        return db.Deals.Include(d => d.Unit).Include(d => d.Payments).AsSplitQuery();
    }
}
