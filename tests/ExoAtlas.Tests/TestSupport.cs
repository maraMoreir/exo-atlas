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
        using var db = Create();
        db.Database.EnsureCreated();
    }

    public ExoAtlasDbContext Create() =>
        new(new DbContextOptionsBuilder<ExoAtlasDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}

public static class Fixtures
{
    public static string SampleCsvPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample-exoplanets.csv");

    public static async Task<ImportStats> ImportSampleAsync(ExoAtlasDbContext db, int batchSize = 4)
    {
        var importer = new ExoplanetImporter(db, Options.Create(new ImportOptions { BatchSize = batchSize }), TimeProvider.System, NullLogger<ExoplanetImporter>.Instance);
        return await importer.ImportAsync(new CsvFileArchiveSource(SampleCsvPath).StreamAsync(null, default), default);
    }

    public static async IAsyncEnumerable<T> ToAsync<T>(IEnumerable<T> items)
    {
        foreach (var i in items) { await Task.Yield(); yield return i; }
    }
}
