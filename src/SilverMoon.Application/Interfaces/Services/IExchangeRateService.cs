using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IExchangeRateService
{
    Task<ExchangeRateResponse> GetLatestAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the rates that are missing and tells the open windows. Returns false when the source did not have them all.</summary>
    Task<bool> UpdateAsync(CancellationToken cancellationToken = default);
}
