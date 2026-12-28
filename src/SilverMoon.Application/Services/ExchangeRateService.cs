using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Services;

public class ExchangeRateService : IExchangeRateService
{
    private const int BatchSize = 25;

    private readonly IExchangeRateStore _rates;
    private readonly IExchangeRateSource _source;
    private readonly IChangeNotifier _notifier;
    private readonly TimeProvider _timeProvider;

    public ExchangeRateService(IExchangeRateStore rates, IExchangeRateSource source, IChangeNotifier notifier, TimeProvider timeProvider)
    {
        _rates = rates;
        _source = source;
        _notifier = notifier;
        _timeProvider = timeProvider;
    }

    public async Task<ExchangeRateResponse> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        var latest = await _rates.GetLatestAsync(cancellationToken);
        return new ExchangeRateResponse { Date = latest?.Date, UsdRate = latest?.UsdRate };
    }

    public async Task<bool> UpdateAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var missing = await _rates.GetMissingAsync(today, cancellationToken);
        var isComplete = true;
        foreach (var batch in missing.Chunk(BatchSize))
        {
            var added = 0;
            foreach (var date in batch)
            {
                if (await _source.GetUsdRateAsync(date, cancellationToken) is { } rate and > 0)
                {
                    _rates.Add(new ExchangeRate(date, rate));
                    added++;
                }
                else
                {
                    isComplete = false;
                }
            }

            if (added > 0)
            {
                await _rates.SaveChangesAsync(cancellationToken);
                await _notifier.NotifyRatesAsync(cancellationToken);
            }
        }

        return isComplete;
    }
}
