using ExoAtlas.Domain.Imports;
using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Importing;
using ExoAtlas.Infrastructure.Media;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Tests;

public class RegressionTests : IDisposable
{
    private readonly TestDb _db = new();
    public void Dispose() => _db.Dispose();

    private static ExoplanetImporter Importer(ExoAtlasDbContext db) =>
        new(db, Options.Create(new ImportOptions { BatchSize = 10 }), TimeProvider.System, NullLogger<ExoplanetImporter>.Instance);

    [Fact]
    public async Task Reimport_persists_changed_values_with_no_tracking_default()
    {
        ArchivePlanetRow Row(double radius, string spec) => new() { PlanetName = "X b", HostName = "X", RadiusEarth = radius, EquilibriumTempK = 250, SpectralType = spec };

        await using (var db = _db.Create()) await Importer(db).ImportAsync(Fixtures.ToAsync([Row(1.0, "G2 V")]), default);
        await using (var db = _db.Create())
        {
            var stats = await Importer(db).ImportAsync(Fixtures.ToAsync([Row(2.0, "K1 V")]), default);
            Assert.Equal(1, stats.Updated);
        }
        await using var check = _db.Create();
        var p = await check.Exoplanets.Include(x => x.HostStar).SingleAsync();
        Assert.Equal(2.0, p.RadiusEarth);
        Assert.Equal("K", p.HostStar.SpectralClass);
        Assert.Equal(1, await check.HostStars.CountAsync());
    }

    private sealed class FakeArchive(params ArchivePlanetRow[] rows) : IExoplanetArchiveSource
    {
        public IAsyncEnumerable<ArchivePlanetRow> StreamAsync(DateTimeOffset? updatedSince, CancellationToken ct) => Fixtures.ToAsync(rows);
    }

    private sealed class EmptyLibrary : INasaImageLibrary
    {
        public Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int max, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<NasaImage>>([new NasaImage("id-" + query, query, null, null, null, null)]);
    }

    [Fact]
    public async Task Import_run_is_finalized_with_status_and_counts()
    {
        await using var db = _db.Create();
        var media = new MediaEnricher(_db.Create(), new EmptyLibrary(), Options.Create(new NasaImageLibraryOptions()), TimeProvider.System, NullLogger<MediaEnricher>.Instance);
        var orchestrator = new ImportOrchestrator(db, new FakeArchive(new ArchivePlanetRow { PlanetName = "A b", HostName = "A", RadiusEarth = 1 }),
            Importer(db), media, Options.Create(new ImportOptions()), TimeProvider.System, NullLogger<ImportOrchestrator>.Instance);

        await orchestrator.RunAsync(default);

        await using var check = _db.Create();
        var run = await check.ImportRuns.SingleAsync();
        Assert.Equal(ImportStatus.Succeeded, run.Status);
        Assert.Equal(ImportKind.Full, run.Kind);
        Assert.Equal(1, run.RowsRead);
        Assert.Equal(1, run.PlanetsInserted);
        Assert.NotNull(run.FinishedAt);
    }

    [Fact]
    public void Relative_sqlite_path_resolves_against_repo_root()
    {
        var root = SqlitePaths.FindRoot(AppContext.BaseDirectory);
        Assert.NotNull(root);
        var cs = SqlitePaths.Resolve("Data Source=data/x.db");
        Assert.Contains(Path.Combine(root!, "data", "x.db"), cs);
        Assert.Equal("Data Source=:memory:", SqlitePaths.Resolve("Data Source=:memory:"));
    }
}
