using ExoAtlas.Domain.Planets;
using ExoAtlas.Infrastructure;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ExoAtlas.Tests;

public class MigrationTests
{
    private static ExoAtlasDbContext CreateContext(DatabaseProvider provider, string connectionString)
    {
        var builder = new DbContextOptionsBuilder<ExoAtlasDbContext>();
        DependencyInjection.ConfigureProvider(builder, provider, connectionString);
        return new ExoAtlasDbContext(builder.Options);
    }

    [Fact]
    public void Sqlite_migrations_match_the_model()
    {
        using var dbContext = CreateContext(DatabaseProvider.Sqlite, "Data Source=:memory:");
        Assert.NotEmpty(dbContext.Database.GetMigrations());
        Assert.False(dbContext.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Postgres_migrations_match_the_model()
    {
        using var dbContext = CreateContext(DatabaseProvider.Postgres, "Host=localhost;Database=exoatlas_test");
        Assert.NotEmpty(dbContext.Database.GetMigrations());
        Assert.False(dbContext.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Postgres_search_columns_use_trigram_indexes()
    {
        using var dbContext = CreateContext(DatabaseProvider.Postgres, "Host=localhost;Database=exoatlas_test");
        var model = dbContext.GetService<IDesignTimeModel>().Model;

        foreach (var entityType in new[] { typeof(Exoplanet), typeof(HostStar) })
        {
            var searchIndex = model.FindEntityType(entityType)!.GetIndexes()
                .Single(index => index.Properties.Count == 1 && index.Properties[0].Name == nameof(Exoplanet.SearchName));
            Assert.Equal("gin", searchIndex.GetMethod());
            Assert.Equal(["gin_trgm_ops"], searchIndex.GetOperators());
        }
        Assert.Contains(model.GetPostgresExtensions(), extension => extension.Name == "pg_trgm");
    }

    [Fact]
    public async Task Legacy_sqlite_database_without_history_is_rebuilt_from_migrations()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"exoatlas-legacy-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath}";
        try
        {
            await using (var legacyContext = new ExoAtlasDbContext(
                new DbContextOptionsBuilder<ExoAtlasDbContext>().UseSqlite(connectionString).Options))
            {
                await legacyContext.Database.EnsureCreatedAsync();
                legacyContext.HostStars.Add(new HostStar { Name = "Legacy", SearchName = "legacy" });
                await legacyContext.SaveChangesAsync();
            }

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:ExoAtlas"] = connectionString })
                .Build();
            await using var services = new ServiceCollection()
                .AddLogging()
                .AddExoAtlasPersistence(configuration)
                .BuildServiceProvider();

            await DatabaseInitializer.InitializeAsync(services);

            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ExoAtlasDbContext>();
            Assert.NotEmpty(await dbContext.Database.GetAppliedMigrationsAsync());
            Assert.Equal(0, await dbContext.HostStars.CountAsync());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var databaseFile in new[] { databasePath, databasePath + "-wal", databasePath + "-shm" })
            {
                if (File.Exists(databaseFile)) File.Delete(databaseFile);
            }
        }
    }
}
