using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Interfaces;

public interface IExchangeRateStore
{
    Task<IReadOnlyList<ExchangeRate>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ExchangeRate?> GetLatestAsync(CancellationToken cancellationToken = default);

    /// <summary>Today and the days with an expense or a partner's money that have no rate yet, newest first; no days after today.</summary>
    Task<IReadOnlyList<DateOnly>> GetMissingAsync(DateOnly today, CancellationToken cancellationToken = default);

    void Add(ExchangeRate rate);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
