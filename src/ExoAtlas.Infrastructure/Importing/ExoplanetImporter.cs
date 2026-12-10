using ExoAtlas.Domain;
using ExoAtlas.Domain.Media;
using ExoAtlas.Domain.Planets;
using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Importing;

public sealed class ExoplanetImporter(
    ExoAtlasDbContext dbContext,
    IOptions<ImportOptions> options,
    TimeProvider timeProvider,
    ILogger<ExoplanetImporter> logger)
{
    public async Task<ImportStats> ImportAsync(IAsyncEnumerable<ArchivePlanetRow> rows, CancellationToken cancellationToken)
    {
        var batchSize = Math.Max(1, options.Value.BatchSize);
        var batch = new List<NormalizedPlanet>(batchSize);
        int rowsRead = 0, rowsRejected = 0, inserted = 0, updated = 0, batchesSaved = 0;
        DateTimeOffset? watermark = null;

        async Task SaveBatchAsync()
        {
            var (batchInserted, batchUpdated) = await UpsertBatchAsync(batch, cancellationToken);
            inserted += batchInserted;
            updated += batchUpdated;
            batchesSaved++;
            batch.Clear();
            logger.LogInformation("Import batch {Batch} saved: {Inserted} inserted, {Updated} updated, {RowsRead} rows read",
                batchesSaved, batchInserted, batchUpdated, rowsRead);
        }

        await foreach (var row in rows.WithCancellation(cancellationToken))
        {
            rowsRead++;
            if (row.RowUpdatedAt is { } rowUpdatedAt && (watermark is null || rowUpdatedAt > watermark))
                watermark = rowUpdatedAt;

            var planet = PlanetNormalizer.Normalize(row);
            if (planet is null)
            {
                rowsRejected++;
                logger.LogWarning("Rejected archive row {RowNumber}: missing planet or host name ({PlanetName}, {HostName})",
                    rowsRead, row.PlanetName, row.HostName);
                continue;
            }

            batch.Add(planet);
            if (batch.Count >= batchSize)
                await SaveBatchAsync();
        }

        if (batch.Count > 0)
            await SaveBatchAsync();

        logger.LogInformation("Planet import finished: {RowsRead} read, {Rejected} rejected, {Inserted} inserted, {Updated} updated in {Batches} batches",
            rowsRead, rowsRejected, inserted, updated, batchesSaved);
        return new ImportStats(rowsRead, rowsRejected, inserted, updated, watermark);
    }

    private async Task<(int Inserted, int Updated)> UpsertBatchAsync(List<NormalizedPlanet> batch, CancellationToken cancellationToken)
    {
        var latestByName = batch
            .GroupBy(planet => planet.Name, StringComparer.Ordinal)
            .Select(duplicates => duplicates.Last())
            .ToList();
        var starNames = latestByName.Select(planet => planet.Star.Name).Distinct(StringComparer.Ordinal).ToList();
        var planetNames = latestByName.Select(planet => planet.Name).ToList();

        var starsByName = await dbContext.HostStars.AsTracking()
            .Where(star => starNames.Contains(star.Name))
            .ToDictionaryAsync(star => star.Name, StringComparer.Ordinal, cancellationToken);
        var planetsByName = await dbContext.Exoplanets.AsTracking()
            .Where(planet => planetNames.Contains(planet.Name))
            .ToDictionaryAsync(planet => planet.Name, StringComparer.Ordinal, cancellationToken);

        var importedAt = timeProvider.GetUtcNow();
        int inserted = 0, updated = 0;
        foreach (var normalized in latestByName)
        {
            if (!starsByName.TryGetValue(normalized.Star.Name, out var star))
            {
                star = new HostStar { Name = normalized.Star.Name, SearchName = normalized.Star.Name.ToLowerInvariant() };
                dbContext.HostStars.Add(star);
                starsByName[star.Name] = star;
            }
            MergeStar(star, normalized.Star);

            if (planetsByName.TryGetValue(normalized.Name, out var planet))
            {
                updated++;
            }
            else
            {
                planet = new Exoplanet { Name = normalized.Name };
                dbContext.Exoplanets.Add(planet);
                inserted++;
            }

            planet.HostStar = star;
            planet.DiscoveryMethod = normalized.DiscoveryMethod;
            planet.DiscoveryYear = normalized.DiscoveryYear;
            planet.DiscoveryFacility = normalized.DiscoveryFacility;
            planet.ApplyMeasurements(normalized.Measurements, star.LuminositySun);
            planet.DerivedFields = normalized.DerivedFields.Count == 0 ? null : string.Join(',', normalized.DerivedFields);
            planet.MediaTopics = string.Join(',', MediaTopics.Resolve(planet.DiscoveryFacility, planet.HabitabilityClass));
            planet.SourceUpdatedAt = normalized.SourceUpdatedAt;
            planet.ImportedAt = importedAt;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        dbContext.ChangeTracker.Clear();
        return (inserted, updated);
    }

    /// <summary>Composite rows can omit a value an earlier row had, so known values are kept instead of overwritten with null.</summary>
    private static void MergeStar(HostStar star, NormalizedStar source)
    {
        star.SpectralType = source.SpectralType ?? star.SpectralType;
        star.SpectralClass = HostStar.SpectralClassOf(star.SpectralType);
        star.EffectiveTempK = source.EffectiveTempK ?? star.EffectiveTempK;
        star.RadiusSun = source.RadiusSun ?? star.RadiusSun;
        star.MassSun = source.MassSun ?? star.MassSun;
        star.LuminositySun = source.LuminositySun ?? star.LuminositySun;
        star.Metallicity = source.Metallicity ?? star.Metallicity;
        star.DistanceParsecs = source.DistanceParsecs ?? star.DistanceParsecs;
        star.DistanceLightYears = Units.ToLightYears(star.DistanceParsecs);
        star.RightAscensionDeg = source.RightAscensionDeg ?? star.RightAscensionDeg;
        star.DeclinationDeg = source.DeclinationDeg ?? star.DeclinationDeg;
        star.StarsInSystem = source.StarsInSystem ?? star.StarsInSystem;
        star.PlanetsInSystem = source.PlanetsInSystem ?? star.PlanetsInSystem;
    }
}
