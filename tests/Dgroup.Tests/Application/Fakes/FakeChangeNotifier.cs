using Dgroup.Application.Interfaces;
using Dgroup.Application.Models;

namespace Dgroup.Tests.Application.Fakes;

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
