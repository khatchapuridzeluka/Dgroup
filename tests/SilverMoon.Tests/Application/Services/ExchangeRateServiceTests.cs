using SilverMoon.Application.Services;
using SilverMoon.Tests.Application.Fakes;

namespace SilverMoon.Tests.Application.Services;

public class ExchangeRateServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static readonly DateOnly Earlier = new(2025, 1, 22);

    private readonly FakeData _data = new();
    private readonly FakeExchangeRateSource _source = new();
    private readonly FakeChangeNotifier _notifier = new();
    private readonly ExchangeRateService _service;

    public ExchangeRateServiceTests()
    {
        _service = new ExchangeRateService(new FakeExchangeRateStore(_data), _source, _notifier, new FakeTimeProvider());
        _data.AddExpense("ბეტონი", 100, date: Earlier);
    }

    [Fact]
    public async Task Update_AsksOnceForEveryMissingDay()
    {
        _source.Rates[Today] = 2.62m;
        _source.Rates[Earlier] = 2.8515m;

        Assert.True(await _service.UpdateAsync(TestContext.Current.CancellationToken));
        Assert.True(await _service.UpdateAsync(TestContext.Current.CancellationToken));

        Assert.Equal([Today, Earlier], _source.Asked);
        Assert.Equal(1, _notifier.RateNotices);
        Assert.Equal(2.62m, (await _service.GetLatestAsync(TestContext.Current.CancellationToken)).UsdRate);
    }

    [Fact]
    public async Task Update_KeepsWhatItGot_WhenADayIsMissing()
    {
        _source.Rates[Earlier] = 2.8515m;

        Assert.False(await _service.UpdateAsync(TestContext.Current.CancellationToken));

        Assert.Equal(Earlier, Assert.Single(_data.Rates).Date);
    }
}
