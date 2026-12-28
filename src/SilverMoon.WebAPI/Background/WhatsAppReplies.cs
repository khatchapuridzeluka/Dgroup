using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.Extensions.Caching.Memory;

namespace SilverMoon.WebAPI.Background;

/// <summary>Answers the queued WhatsApp messages one after another, each once, even when Meta sends it again.</summary>
public class WhatsAppReplies(WhatsAppQueue queue, IServiceScopeFactory scopes, IMemoryCache seen, ILogger<WhatsAppReplies> logger)
    : BackgroundService
{
    private static readonly TimeSpan Remembered = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            var key = "whatsapp:" + message.Id;
            if (seen.TryGetValue(key, out _))
            {
                continue;
            }

            seen.Set(key, true, Remembered);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var answered = await scope.ServiceProvider.GetRequiredService<IWhatsAppService>().HandleAsync(message, stoppingToken);
                if (!answered)
                {
                    logger.LogWarning("A WhatsApp message from a number not in WhatsApp:Contacts (ending {End}) was ignored.", message.From[^3..]);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "A WhatsApp message could not be answered.");
            }
        }
    }
}
