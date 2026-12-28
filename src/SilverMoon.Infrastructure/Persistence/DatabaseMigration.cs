using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace SilverMoon.Infrastructure.Persistence;

public static class DatabaseMigration
{
    private const int Attempts = 20;
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseMigration));

        var pending = await GetPendingAsync(db, logger, cancellationToken);
        if (pending.Count == 0)
        {
            return;
        }

        logger.LogInformation("Applying {Count} database migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// Waits for a database that is still starting, as it is right after its container was started. The table of applied
    /// migrations is created before it is asked, so that a new database does not log errors about a missing table.
    /// </summary>
    private static async Task<IReadOnlyList<string>> GetPendingAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (await db.GetService<IRelationalDatabaseCreator>().ExistsAsync(cancellationToken))
                {
                    await db.GetService<IHistoryRepository>().CreateIfNotExistsAsync(cancellationToken);
                }

                return (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            }
            catch (NpgsqlException ex) when (ex.IsTransient && attempt < Attempts)
            {
                logger.LogWarning("Waiting for the database. If it is not running: docker compose up -d ({Problem})", ex.Message);
                await Task.Delay(Pause, cancellationToken);
            }
        }
    }
}
