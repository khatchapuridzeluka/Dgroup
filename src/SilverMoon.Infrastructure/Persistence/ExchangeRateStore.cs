using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class ExchangeRateStore(AppDbContext db) : IExchangeRateStore
{
    public async Task<IReadOnlyList<ExchangeRate>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await db.ExchangeRates.AsNoTracking().OrderBy(r => r.Date).ToListAsync(cancellationToken);
    }

    public Task<ExchangeRate?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        return db.ExchangeRates.AsNoTracking().OrderByDescending(r => r.Date).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DateOnly>> GetMissingAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        var used = await db.Expenses.Select(e => e.Date)
            .Union(db.FundingEntries.Where(e => e.Date != null).Select(e => e.Date!.Value))
            .Where(date => date < today)
            .ToListAsync(cancellationToken);
        var known = await db.ExchangeRates.Select(r => r.Date).ToListAsync(cancellationToken);
        return used.Append(today).Except(known).OrderDescending().ToList();
    }

    public void Add(ExchangeRate rate)
    {
        db.ExchangeRates.Add(rate);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
