using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Common;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeExchangeRateStore(FakeData data) : FakeStore(data), IExchangeRateStore
{
    public Task<IReadOnlyList<ExchangeRate>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ExchangeRate>>(Data.Rates);
    }

    public Task<ExchangeRate?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Rates.MaxBy(r => r.Date));
    }

    public Task<IReadOnlyList<DateOnly>> GetMissingAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<DateOnly>>(
            Data.Expenses.Select(e => e.Date).Append(today).Distinct().Except(Data.Rates.Select(r => r.Date)).OrderDescending().ToList());
    }

    public void Add(ExchangeRate rate)
    {
        Data.Rates.Add(rate);
    }
}
