namespace SilverMoon.Application.Interfaces;

public interface IExchangeRateSource
{
    /// <summary>Lari per one dollar on that day; null when the source has no rate for it.</summary>
    Task<decimal?> GetUsdRateAsync(DateOnly date, CancellationToken cancellationToken = default);
}
