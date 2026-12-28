using SilverMoon.Application.Models;

namespace SilverMoon.Application.Interfaces;

/// <summary>Tells every open window that something was saved.</summary>
public interface IChangeNotifier
{
    Task NotifyAsync(DataChange change, CancellationToken cancellationToken = default);

    /// <summary>New exchange rates came in, so every converted total has to be read again.</summary>
    Task NotifyRatesAsync(CancellationToken cancellationToken = default);
}
