using SilverMoon.Application.Interfaces;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeExchangeRateSource : IExchangeRateSource
{
    public Dictionary<DateOnly, decimal> Rates { get; } = [];

    public List<DateOnly> Asked { get; } = [];

    public Task<decimal?> GetUsdRateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        Asked.Add(date);
        return Task.FromResult<decimal?>(Rates.TryGetValue(date, out var rate) ? rate : null);
    }
}
