using ExoAtlas.Domain.Media;
using ExoAtlas.Domain.Planets;
using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Importing;

/// <summary>Consumes a stream of archive rows and upserts host stars and planets in fixed-size batches.</summary>
public sealed class ExoplanetImporter(ExoAtlasDbContext db, IOptions<ImportOptions> options, TimeProvider clock, ILogger<ExoplanetImporter> logger)
{
    public async Task<ImportStats> ImportAsync(IAsyncEnumerable<ArchivePlanetRow> rows, CancellationToken ct)
    {
        var batchSize = Math.Max(1, options.Value.BatchSize);
        var batch = new List<NormalizedPlanet>(batchSize);
        int read = 0, rejected = 0, inserted = 0, updated = 0, batches = 0;
        DateTimeOffset? watermark = null;

        await foreach (var row in rows.WithCancellation(ct))
        {
            read++;
            if (row.RowUpdatedAt is { } u && (watermark is null || u > watermark)) watermark = u;

            var planet = PlanetNormalizer.Normalize(row);
            if (planet is null)
            {
                rejected++;
                logger.LogWarning("Rejected archive row {RowNumber}: missing planet or host name ({PlanetName}, {HostName})", read, row.PlanetName, row.HostName);
                continue;
            }

            batch.Add(planet);
            if (batch.Count >= batchSize)
            {
                var (i, u2) = await FlushAsync(batch, ct);
                inserted += i; updated += u2; batches++;
                logger.LogInformation("Import batch {Batch} saved: {Inserted} inserted, {Updated} updated, {RowsRead} rows read", batches, i, u2, read);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            var (i, u2) = await FlushAsync(batch, ct);
            inserted += i; updated += u2; batches++;
        }

        logger.LogInformation("Planet import finished: {RowsRead} read, {Rejected} rejected, {Inserted} inserted, {Updated} updated in {Batches} batches",
            read, rejected, inserted, updated, batches);
        return new ImportStats(read, rejected, inserted, updated, watermark);
    }

    private async Task<(int Inserted, int Updated)> FlushAsync(List<NormalizedPlanet> batch, CancellationToken ct)
    {
        // The archive can contain the same planet twice in a stream; last row wins.
        var planets = batch.GroupBy(p => p.Name, StringComparer.Ordinal).Select(g => g.Last()).ToList();
        var starNames = planets.Select(p => p.Star.Name).Distinct(StringComparer.Ordinal).ToList();
        var planetNames = planets.Select(p => p.Name).ToList();

        var stars = await db.HostStars.AsTracking().Where(s => starNames.Contains(s.Name)).ToDictionaryAsync(s => s.Name, StringComparer.Ordinal, ct);
        var existing = await db.Exoplanets.AsTracking().Where(p => planetNames.Contains(p.Name)).ToDictionaryAsync(p => p.Name, StringComparer.Ordinal, ct);

        var now = clock.GetUtcNow();
        int inserted = 0, updated = 0;
        foreach (var p in planets)
        {
            if (!stars.TryGetValue(p.Star.Name, out var star))
            {
                star = new HostStar { Name = p.Star.Name };
                db.HostStars.Add(star);
                stars[star.Name] = star;
            }
            ApplyStar(star, p.Star);

            if (!existing.TryGetValue(p.Name, out var planet))
            {
                planet = new Exoplanet { Name = p.Name };
                db.Exoplanets.Add(planet);
                inserted++;
            }
            else updated++;

            planet.HostStar = star;
            planet.DiscoveryMethod = p.DiscoveryMethod;
            planet.DiscoveryYear = p.DiscoveryYear;
            planet.DiscoveryFacility = p.DiscoveryFacility;
            planet.ApplyMeasurements(p.Measurements, star.LuminositySun);
            planet.DerivedFields = p.DerivedFields.Count == 0 ? null : string.Join(',', p.DerivedFields);
            planet.MediaTopics = string.Join(',', MediaTopics.Resolve(planet.DiscoveryFacility, planet.HabitabilityClass));
            planet.SourceUpdatedAt = p.SourceUpdatedAt;
            planet.ImportedAt = now;
        }

        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear(); // bound memory: nothing from previous batches stays tracked
        return (inserted, updated);
    }

    private static void ApplyStar(HostStar star, NormalizedStar s)
    {
        // Composite rows can omit a value that an earlier row had: keep known values instead of overwriting with null.
        star.SpectralType = s.SpectralType ?? star.SpectralType;
        star.SpectralClass = HostStar.SpectralClassOf(star.SpectralType);
        star.EffectiveTempK = s.EffectiveTempK ?? star.EffectiveTempK;
        star.RadiusSun = s.RadiusSun ?? star.RadiusSun;
        star.MassSun = s.MassSun ?? star.MassSun;
        star.LuminositySun = s.LuminositySun ?? star.LuminositySun;
        star.Metallicity = s.Metallicity ?? star.Metallicity;
        star.DistanceParsecs = s.DistanceParsecs ?? star.DistanceParsecs;
        star.DistanceLightYears = star.DistanceParsecs is { } pc ? Math.Round(pc * Domain.Units.LightYearsPerParsec, 4) : null;
        star.RightAscensionDeg = s.RightAscensionDeg ?? star.RightAscensionDeg;
        star.DeclinationDeg = s.DeclinationDeg ?? star.DeclinationDeg;
        star.StarsInSystem = s.StarsInSystem ?? star.StarsInSystem;
        star.PlanetsInSystem = s.PlanetsInSystem ?? star.PlanetsInSystem;
    }
}
