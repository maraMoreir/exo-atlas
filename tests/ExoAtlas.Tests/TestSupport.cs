using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Importing;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Tests;

public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDb()
    {
        _connection.Open();
        using var dbContext = Create();
        dbContext.Database.Migrate();
    }

    /// <summary>NoTracking by default, so tests fail if write paths forget AsTracking().</summary>
    public ExoAtlasDbContext Create() =>
        new(new DbContextOptionsBuilder<ExoAtlasDbContext>()
            .UseSqlite(_connection, sqlite => sqlite.MigrationsAssembly(DatabaseOptions.SqliteMigrationsAssembly))
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options);

    public void Dispose() => _connection.Dispose();
}

public static class Fixtures
{
    public static string SampleCsvPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample-exoplanets.csv");

    public static ExoplanetImporter CreateImporter(ExoAtlasDbContext dbContext, int batchSize = 4) =>
        new(dbContext, Options.Create(new ImportOptions { BatchSize = batchSize }), TimeProvider.System, NullLogger<ExoplanetImporter>.Instance);

    public static async Task<ImportStats> ImportSampleAsync(ExoAtlasDbContext dbContext, int batchSize = 4) =>
        await CreateImporter(dbContext, batchSize).ImportAsync(new CsvFileArchiveSource(SampleCsvPath).StreamAsync(default), default);

    public static async IAsyncEnumerable<TItem> ToAsync<TItem>(IEnumerable<TItem> items)
    {
        foreach (var item in items)
        {
            await Task.Yield();
            yield return item;
        }
    }
}
