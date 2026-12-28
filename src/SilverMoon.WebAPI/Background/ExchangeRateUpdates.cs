using SilverMoon.Application.Interfaces.Services;

namespace SilverMoon.WebAPI.Background;

/// <summary>
/// Looks every minute whether a day needs a rate: a new day began, or an expense with an older date was added. The bank is
/// asked only then, and after a failure not again for ten minutes.
/// </summary>
public class ExchangeRateUpdates(IServiceScopeFactory scopes, ILogger<ExchangeRateUpdates> logger) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var isComplete = await UpdateAsync(stoppingToken);
            await Task.Delay(isComplete ? Pause : PauseAfterFailure, stoppingToken);
        }
    }

    private async Task<bool> UpdateAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IExchangeRateService>().UpdateAsync(stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("The exchange rates could not be updated, the known ones stay in use: {Problem}", ex.Message);
            return false;
        }
    }
}
