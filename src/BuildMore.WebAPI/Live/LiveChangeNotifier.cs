using BuildMore.Application.Interfaces;
using BuildMore.Application.Models;
using Microsoft.AspNetCore.SignalR;

namespace BuildMore.WebAPI.Live;

public class LiveChangeNotifier(IHubContext<LiveHub> hub, ILogger<LiveChangeNotifier> logger) : IChangeNotifier
{
    public Task NotifyAsync(DataChange change, CancellationToken cancellationToken = default)
    {
        return SendAsync(() => hub.Clients.All.SendAsync(LiveHub.ChangedEvent, change, CancellationToken.None));
    }

    public Task NotifyRatesAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync(() => hub.Clients.All.SendAsync(LiveHub.RatesEvent, CancellationToken.None));
    }

    private async Task SendAsync(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "The change was saved, but telling the open windows failed");
        }
    }
}
