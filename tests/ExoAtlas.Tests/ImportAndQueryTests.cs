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
    private readonly TestDb _testDb = new();
    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task Sample_import_upserts_in_batches_and_rejects_bad_rows()
    {
        await using var dbContext = _testDb.Create();
        var stats = await Fixtures.ImportSampleAsync(dbContext, batchSize: 4);

        Assert.Equal(14, stats.RowsRead);
        Assert.Equal(1, stats.RowsRejected);
        Assert.Equal(13, stats.Inserted);
        Assert.Equal(new DateTimeOffset(2024, 7, 20, 0, 0, 0, TimeSpan.Zero), stats.Watermark);
        Assert.Equal(13, await dbContext.Exoplanets.CountAsync());
        Assert.Equal(12, await dbContext.HostStars.CountAsync());
    }

    [Fact]
    public async Task Reimport_updates_instead_of_duplicating()
    {
        await using (var dbContext = _testDb.Create()) await Fixtures.ImportSampleAsync(dbContext);
        await using (var dbContext = _testDb.Create())
        {
            var stats = await Fixtures.ImportSampleAsync(dbContext);
            Assert.Equal(0, stats.Inserted);
            Assert.Equal(13, stats.Updated);
            Assert.Equal(13, await dbContext.Exoplanets.CountAsync());
        }
    }

    [Fact]
    public async Task Import_computes_habitability_and_derived_fields()
    {
        await using var dbContext = _testDb.Create();
        await Fixtures.ImportSampleAsync(dbContext);

        var pulsar = await dbContext.Exoplanets.SingleAsync(planet => planet.Name == "PSR B1257+12 c");
        Assert.Equal(HabitabilityClass.InsufficientData, pulsar.HabitabilityClass);
        Assert.Null(pulsar.HabitabilityValue);

        var trappist = await dbContext.Exoplanets.SingleAsync(planet => planet.Name == "TRAPPIST-1 e");
        Assert.Equal(HabitabilityClass.High, trappist.HabitabilityClass);
        Assert.Contains("habitable-zone", trappist.MediaTopicList);

        var peg = await dbContext.Exoplanets.SingleAsync(planet => planet.Name == "51 Peg b");
        Assert.Contains("equilibriumTemperature", peg.DerivedFields);
        Assert.Contains("insolation", peg.DerivedFields);
        Assert.Equal(HabitabilityClass.Low, peg.HabitabilityClass);

        var toi = await dbContext.Exoplanets.SingleAsync(planet => planet.Name == "TOI-700 d");
        Assert.Equal("tess", toi.MediaTopicList[0]);
    }

    [Fact]
    public async Task Combined_filters_sorting_and_paging()
    {
        await using (var dbContext = _testDb.Create()) await Fixtures.ImportSampleAsync(dbContext);
        await using var readContext = _testDb.Create();
        var queryService = new ExoplanetQueryService(readContext);

        var result = await queryService.SearchAsync(new ExoplanetSearchQuery
        {
            MaxRadius = 2.0,
            MinTemperature = 200,
            MaxTemperature = 300,
            MaxDistance = 100,
            DiscoveryMethods = ["transit"],
            SortBy = "distance",
            SortDir = SortDirection.Asc,
            PageSize = 2,
        }, default);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(["TRAPPIST-1 e", "LHS 1140 b"], result.Items.Select(item => item.Name));
    }

    [Fact]
    public async Task Unknown_values_sort_last_in_both_directions()
    {
        await using (var dbContext = _testDb.Create()) await Fixtures.ImportSampleAsync(dbContext);
        await using var readContext = _testDb.Create();
        var queryService = new ExoplanetQueryService(readContext);

        foreach (var direction in new[] { SortDirection.Asc, SortDirection.Desc })
        {
            var result = await queryService.SearchAsync(new ExoplanetSearchQuery { SortBy = "habitability", SortDir = direction, PageSize = 100 }, default);
            Assert.Equal("PSR B1257+12 c", result.Items[^1].Name);
            Assert.Equal(13, result.TotalCount);
        }
    }

    [Fact]
    public async Task Habitability_class_and_spectral_filters()
    {
        await using (var dbContext = _testDb.Create()) await Fixtures.ImportSampleAsync(dbContext);
        await using var readContext = _testDb.Create();
        var queryService = new ExoplanetQueryService(readContext);

        var insufficient = await queryService.SearchAsync(new ExoplanetSearchQuery { HabitabilityClasses = [HabitabilityClass.InsufficientData] }, default);
        Assert.Equal(["PSR B1257+12 c"], insufficient.Items.Select(item => item.Name));
        Assert.Equal("Insufficient Data", insufficient.Items[0].HabitabilityLabel);

        var gStars = await queryService.SearchAsync(new ExoplanetSearchQuery { SpectralClasses = ["g"], Search = "kepler" }, default);
        Assert.Equal(["Kepler-22 b", "Kepler-452 b"], gStars.Items.Select(item => item.Name));
    }

    [Fact]
    public async Task Paging_reports_total_pages()
    {
        await using (var dbContext = _testDb.Create()) await Fixtures.ImportSampleAsync(dbContext);
        await using var readContext = _testDb.Create();
        var result = await new ExoplanetQueryService(readContext).SearchAsync(new ExoplanetSearchQuery { Page = 3, PageSize = 5 }, default);
        Assert.Equal(13, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(3, result.Items.Count);
    }

    [Fact]
    public async Task Importer_streams_from_any_async_source()
    {
        await using var dbContext = _testDb.Create();
        var importer = new ExoplanetImporter(dbContext, Options.Create(new ImportOptions { BatchSize = 1 }), TimeProvider.System, NullLogger<ExoplanetImporter>.Instance);
        var rows = Enumerable.Range(0, 25).Select(index => new ArchivePlanetRow { PlanetName = $"P{index} b", HostName = $"S{index % 5}", RadiusEarth = 1 });
        var stats = await importer.ImportAsync(Fixtures.ToAsync(rows), default);
        Assert.Equal(25, stats.Inserted);
        Assert.Equal(5, await dbContext.HostStars.CountAsync());
        Assert.Empty(dbContext.ChangeTracker.Entries());
    }
}
