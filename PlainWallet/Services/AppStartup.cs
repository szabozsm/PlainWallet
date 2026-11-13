using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PlainWallet.Data;

namespace PlainWallet.Services;

internal static class AppStartup
{
    private static readonly object InitializationLock = new();
    private static Task? _initializationTask;

    public static Task InitializationTask =>
        _initializationTask ?? throw new InvalidOperationException("App startup has not been initialized.");

    public static void Start(IServiceProvider services)
    {
        lock (InitializationLock)
        {
            _initializationTask ??= InitializeAsync(services);
        }
    }

    private static async Task InitializeAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("AppStartup");
        await Task.Run(async () =>
        {
            logger.LogInformation("Applying database migrations.");
            using (var scope = services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<CardDbContext>();
                await RecoverStaleMigrationLockAsync(dbContext, logger);
                await dbContext.Database.MigrateAsync();
            }

            logger.LogInformation("Loading application settings.");
            SettingsStore.Initialize(services);
            logger.LogInformation("Loading cards.");
            await CardStore.InitializeAsync(services);
        });

        logger.LogInformation("Database initialization complete.");
        _ = Task.Run(async () => await LogoSyncService.TryDownloadAsync());
    }

    private static async Task RecoverStaleMigrationLockAsync(
        CardDbContext dbContext,
        ILogger logger)
    {
        var connection = dbContext.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            await using var tableCheck = connection.CreateCommand();
            tableCheck.CommandText =
                "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = '__EFMigrationsLock';";
            tableCheck.CommandTimeout = 2;
            if (await tableCheck.ExecuteScalarAsync() is null)
                return;

            await using var readLock = connection.CreateCommand();
            readLock.CommandText = "SELECT Timestamp FROM \"__EFMigrationsLock\" WHERE Id = 1;";
            readLock.CommandTimeout = 2;
            var storedTimestamp = await readLock.ExecuteScalarAsync();
            if (storedTimestamp is null ||
                !DateTimeOffset.TryParse(
                    Convert.ToString(storedTimestamp, CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out var lockTimestamp))
            {
                return;
            }

            var lockAge = DateTimeOffset.UtcNow - lockTimestamp;
            if (lockAge <= TimeSpan.FromSeconds(10))
                return;

            await using var deleteLock = connection.CreateCommand();
            deleteLock.CommandText =
                "DELETE FROM \"__EFMigrationsLock\" WHERE Id = 1 AND Timestamp = $timestamp;";
            deleteLock.CommandTimeout = 2;
            var timestampParameter = deleteLock.CreateParameter();
            timestampParameter.ParameterName = "$timestamp";
            timestampParameter.Value = storedTimestamp;
            deleteLock.Parameters.Add(timestampParameter);
            if (await deleteLock.ExecuteNonQueryAsync() > 0)
                logger.LogWarning("Removed a stale SQLite migration lock ({LockAge}).", lockAge);
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}
