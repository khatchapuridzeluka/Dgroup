using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeChangeNotifier : IChangeNotifier
{
    public int RateNotices { get; private set; }

    public Task NotifyAsync(DataChange change, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task NotifyRatesAsync(CancellationToken cancellationToken = default)
    {
        RateNotices++;
        return Task.CompletedTask;
    }
}
