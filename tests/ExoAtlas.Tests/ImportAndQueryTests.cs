using ExoAtlas.Domain.Habitability;
using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Importing;
using ExoAtlas.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Tests;

public class ImportAndQueryTests : IDisposable
{
    private readonly TestDb _db = new();
    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Sample_import_upserts_in_batches_and_rejects_bad_rows()
    {
        await using var db = _db.Create();
        var stats = await Fixtures.ImportSampleAsync(db, batchSize: 4);

        Assert.Equal(14, stats.RowsRead);
        Assert.Equal(1, stats.RowsRejected);
        Assert.Equal(13, stats.Inserted);
        Assert.Equal(new DateTimeOffset(2024, 7, 20, 0, 0, 0, TimeSpan.Zero), stats.Watermark);
        Assert.Equal(13, await db.Exoplanets.CountAsync());
        Assert.Equal(12, await db.HostStars.CountAsync()); // two TRAPPIST-1 planets share a host
    }

    [Fact]
    public async Task Reimport_updates_instead_of_duplicating()
    {
        await using (var db = _db.Create()) await Fixtures.ImportSampleAsync(db);
        await using (var db = _db.Create())
        {
            var stats = await Fixtures.ImportSampleAsync(db);
            Assert.Equal(0, stats.Inserted);
            Assert.Equal(13, stats.Updated);
            Assert.Equal(13, await db.Exoplanets.CountAsync());
        }
    }

    [Fact]
    public async Task Import_computes_habitability_and_derived_fields()
    {
        await using var db = _db.Create();
        await Fixtures.ImportSampleAsync(db);

        var pulsar = await db.Exoplanets.SingleAsync(p => p.Name == "PSR B1257+12 c");
        Assert.Equal(HabitabilityClass.InsufficientData, pulsar.HabitabilityClass);
        Assert.Null(pulsar.HabitabilityValue);

        var trappist = await db.Exoplanets.SingleAsync(p => p.Name == "TRAPPIST-1 e");
        Assert.Equal(HabitabilityClass.High, trappist.HabitabilityClass);
        Assert.Contains("habitable-zone", trappist.MediaTopicList);

        var peg = await db.Exoplanets.SingleAsync(p => p.Name == "51 Peg b");
        Assert.Contains("equilibriumTemperature", peg.DerivedFields);
        Assert.Contains("insolation", peg.DerivedFields);
        Assert.Equal(HabitabilityClass.Low, peg.HabitabilityClass);

        var toi = await db.Exoplanets.SingleAsync(p => p.Name == "TOI-700 d");
        Assert.Equal("tess", toi.MediaTopicList[0]);
    }

    [Fact]
    public async Task Combined_filters_sorting_and_paging()
    {
        await using (var db = _db.Create()) await Fixtures.ImportSampleAsync(db);
        await using var read = _db.Create();
        var svc = new ExoplanetQueryService(read);

        var result = await svc.SearchAsync(new ExoplanetSearchQuery
        {
            MaxRadius = 2.0,
            MinTemperature = 200,
            MaxTemperature = 300,
            MaxDistance = 100, // light-years
            DiscoveryMethods = ["transit"],
            SortBy = "distance",
            SortDir = SortDirection.Asc,
            PageSize = 2,
        }, default);

        // TRAPPIST-1 e (40.5 ly), TOI-700 d (101 ly → excluded), LHS 1140 b (48.9 ly)
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(["TRAPPIST-1 e", "LHS 1140 b"], result.Items.Select(i => i.Name));
    }

    [Fact]
    public async Task Unknown_values_sort_last_in_both_directions()
    {
        await using (var db = _db.Create()) await Fixtures.ImportSampleAsync(db);
        await using var read = _db.Create();
        var svc = new ExoplanetQueryService(read);

        foreach (var dir in new[] { SortDirection.Asc, SortDirection.Desc })
        {
            var r = await svc.SearchAsync(new ExoplanetSearchQuery { SortBy = "habitability", SortDir = dir, PageSize = 100 }, default);
            Assert.Equal("PSR B1257+12 c", r.Items[^1].Name);
            Assert.Equal(13, r.TotalCount);
        }
    }

    [Fact]
    public async Task Habitability_class_and_spectral_filters()
    {
        await using (var db = _db.Create()) await Fixtures.ImportSampleAsync(db);
        await using var read = _db.Create();
        var svc = new ExoplanetQueryService(read);

        var insufficient = await svc.SearchAsync(new ExoplanetSearchQuery { HabitabilityClasses = [HabitabilityClass.InsufficientData] }, default);
        Assert.Equal(["PSR B1257+12 c"], insufficient.Items.Select(i => i.Name));
        Assert.Equal("Insufficient Data", insufficient.Items[0].HabitabilityLabel);

        var gStars = await svc.SearchAsync(new ExoplanetSearchQuery { SpectralClasses = ["g"], Search = "kepler" }, default);
        Assert.Equal(["Kepler-22 b", "Kepler-452 b"], gStars.Items.Select(i => i.Name));
    }

    [Fact]
    public async Task Paging_reports_total_pages()
    {
        await using (var db = _db.Create()) await Fixtures.ImportSampleAsync(db);
        await using var read = _db.Create();
        var r = await new ExoplanetQueryService(read).SearchAsync(new ExoplanetSearchQuery { Page = 3, PageSize = 5 }, default);
        Assert.Equal(13, r.TotalCount);
        Assert.Equal(3, r.TotalPages);
        Assert.Equal(3, r.Items.Count);
    }

    [Fact]
    public async Task Importer_streams_from_any_async_source()
    {
        await using var db = _db.Create();
        var importer = new ExoplanetImporter(db, Options.Create(new ImportOptions { BatchSize = 1 }), TimeProvider.System, NullLogger<ExoplanetImporter>.Instance);
        var rows = Enumerable.Range(0, 25).Select(i => new ArchivePlanetRow { PlanetName = $"P{i} b", HostName = $"S{i % 5}", RadiusEarth = 1 });
        var stats = await importer.ImportAsync(Fixtures.ToAsync(rows), default);
        Assert.Equal(25, stats.Inserted);
        Assert.Equal(5, await db.HostStars.CountAsync());
        Assert.Empty(db.ChangeTracker.Entries()); // tracker cleared after each batch
    }
}
