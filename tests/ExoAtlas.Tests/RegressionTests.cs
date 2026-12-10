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
    private readonly TestDb _testDb = new();
    public void Dispose() => _testDb.Dispose();

    private sealed class FakeArchiveSource(params ArchivePlanetRow[] rows) : IExoplanetArchiveSource
    {
        public IAsyncEnumerable<ArchivePlanetRow> StreamAsync(CancellationToken cancellationToken) => Fixtures.ToAsync(rows);
    }

    private sealed class SingleImageLibrary : INasaImageLibrary
    {
        public Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<NasaImage>>([new NasaImage("id-" + query, query, null, null, null, null)]);
    }

    [Fact]
    public async Task Reimport_persists_changed_values_with_no_tracking_default()
    {
        static ArchivePlanetRow PlanetRow(double radiusEarth, string spectralType) => new()
        {
            PlanetName = "X b",
            HostName = "X",
            RadiusEarth = radiusEarth,
            EquilibriumTempK = 250,
            SpectralType = spectralType,
        };

        await using (var dbContext = _testDb.Create())
            await Fixtures.CreateImporter(dbContext, batchSize: 10).ImportAsync(Fixtures.ToAsync([PlanetRow(1.0, "G2 V")]), default);

        await using (var dbContext = _testDb.Create())
        {
            var stats = await Fixtures.CreateImporter(dbContext, batchSize: 10).ImportAsync(Fixtures.ToAsync([PlanetRow(2.0, "K1 V")]), default);
            Assert.Equal(1, stats.Updated);
        }

        await using var verification = _testDb.Create();
        var planet = await verification.Exoplanets.Include(exoplanet => exoplanet.HostStar).SingleAsync();
        Assert.Equal(2.0, planet.RadiusEarth);
        Assert.Equal("K", planet.HostStar.SpectralClass);
        Assert.Equal(1, await verification.HostStars.CountAsync());
    }

    [Fact]
    public async Task Import_run_is_finalized_with_status_and_counts()
    {
        await using var dbContext = _testDb.Create();
        var mediaEnricher = new MediaEnricher(_testDb.Create(), new SingleImageLibrary(), Options.Create(new NasaImageLibraryOptions()),
            TimeProvider.System, NullLogger<MediaEnricher>.Instance);
        var archiveSource = new FakeArchiveSource(new ArchivePlanetRow { PlanetName = "A b", HostName = "A", RadiusEarth = 1 });
        var orchestrator = new ImportOrchestrator(dbContext, archiveSource, Fixtures.CreateImporter(dbContext, batchSize: 10), mediaEnricher,
            Options.Create(new ImportOptions()), TimeProvider.System, NullLogger<ImportOrchestrator>.Instance);

        await orchestrator.RunAsync(default);

        await using var verification = _testDb.Create();
        var importRun = await verification.ImportRuns.SingleAsync();
        Assert.Equal(ImportStatus.Succeeded, importRun.Status);
        Assert.Equal(ImportKind.Full, importRun.Kind);
        Assert.Equal(1, importRun.RowsRead);
        Assert.Equal(1, importRun.PlanetsInserted);
        Assert.NotNull(importRun.FinishedAt);
    }

    [Fact]
    public void Relative_sqlite_path_resolves_against_repo_root()
    {
        var rootDirectory = SqlitePaths.FindRoot(AppContext.BaseDirectory);
        Assert.NotNull(rootDirectory);
        var connectionString = SqlitePaths.Resolve("Data Source=data/x.db");
        Assert.Contains(Path.Combine(rootDirectory!, "data", "x.db"), connectionString);
        Assert.Equal("Data Source=:memory:", SqlitePaths.Resolve("Data Source=:memory:"));
    }
}
