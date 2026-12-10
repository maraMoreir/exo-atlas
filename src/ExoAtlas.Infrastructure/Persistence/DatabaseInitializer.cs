using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    private const string LegacyMarkerTable = "exoplanets";
    private const string DropLegacyTablesSql =
        "DROP TABLE IF EXISTS \"exoplanets\"; DROP TABLE IF EXISTS \"media_assets\"; DROP TABLE IF EXISTS \"import_runs\"; DROP TABLE IF EXISTS \"host_stars\";";

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.ApplyMigrations) return;

        var dbContext = scope.ServiceProvider.GetRequiredService<ExoAtlasDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        await ResetLegacySqliteSchemaAsync(dbContext, logger, cancellationToken);
        await dbContext.Database.MigrateAsync(cancellationToken);
        if (dbContext.Database.IsSqlite())
            await dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);

        logger.LogInformation("Database ready {Provider}", dbContext.Database.ProviderName);
    }

    /// <summary>
    /// Databases created before migrations existed (EnsureCreated) have tables but no migration history.
    /// The SQLite read model is rebuilt by the next import, so its tables are recreated from the migrations.
    /// </summary>
    private static async Task ResetLegacySqliteSchemaAsync(ExoAtlasDbContext dbContext, ILogger logger, CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsSqlite() || !await dbContext.Database.CanConnectAsync(cancellationToken)) return;

        var appliedMigrations = await dbContext.Database.GetAppliedMigrationsAsync(cancellationToken);
        if (appliedMigrations.Any()) return;

        var legacyTableCount = await dbContext.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS \"Value\" FROM sqlite_master WHERE type = 'table' AND name = {LegacyMarkerTable}")
            .SingleAsync(cancellationToken);
        if (legacyTableCount == 0) return;

        logger.LogWarning("SQLite database was created without migrations; recreating its tables, the next import fills them again");
        await dbContext.Database.ExecuteSqlRawAsync(DropLegacyTablesSql, cancellationToken);
    }
}
