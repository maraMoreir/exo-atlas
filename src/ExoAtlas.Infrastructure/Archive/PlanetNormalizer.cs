using ExoAtlas.Domain;
using ExoAtlas.Domain.Planets;

namespace ExoAtlas.Infrastructure.Archive;

public sealed record NormalizedStar(
    string Name,
    string? SpectralType,
    double? EffectiveTempK,
    double? RadiusSun,
    double? MassSun,
    double? LuminositySun,
    double? Metallicity,
    double? DistanceParsecs,
    double? RightAscensionDeg,
    double? DeclinationDeg,
    int? StarsInSystem,
    int? PlanetsInSystem);

public sealed record NormalizedPlanet(
    string Name,
    NormalizedStar Star,
    string? DiscoveryMethod,
    int? DiscoveryYear,
    string? DiscoveryFacility,
    PlanetMeasurements Measurements,
    IReadOnlyList<string> DerivedFields,
    DateTimeOffset? SourceUpdatedAt);

/// <summary>
/// Converts archive rows to canonical units (R⊕, M⊕, days, AU, K, S⊕, pc, linear L☉) and handles nulls explicitly:
/// invalid values (≤0 where physically impossible, NaN) become null; a few gaps are filled by well-known relations
/// and recorded in <see cref="NormalizedPlanet.DerivedFields"/> so the UI can flag them as estimates.
/// </summary>
public static class PlanetNormalizer
{
    public static NormalizedPlanet? Normalize(ArchivePlanetRow row)
    {
        if (string.IsNullOrWhiteSpace(row.PlanetName) || string.IsNullOrWhiteSpace(row.HostName))
            return null;

        var derived = new List<string>();

        double? radius = Positive(row.RadiusEarth);
        if (radius is null && Positive(row.RadiusJupiter) is { } rj) { radius = rj * Units.EarthRadiiPerJupiterRadius; derived.Add("radius"); }

        double? mass = Positive(row.MassEarth);
        if (mass is null && Positive(row.MassJupiter) is { } mj) { mass = mj * Units.EarthMassesPerJupiterMass; derived.Add("mass"); }

        var teff = Positive(row.StellarTeffK);
        var rStar = Positive(row.StellarRadiusSun);
        var mStar = Positive(row.StellarMassSun);
        var period = Positive(row.OrbitalPeriodDays);

        double? luminosity = row.StellarLogLuminosity is { } logL ? Math.Pow(10, logL) : null;
        if (luminosity is null && teff is { } t && rStar is { } rs)
        {
            luminosity = rs * rs * Math.Pow(t / Units.SolarEffectiveTempK, 4); // Stefan–Boltzmann
            derived.Add("stellarLuminosity");
        }

        double? a = Positive(row.SemiMajorAxisAu);
        if (a is null && period is { } p && mStar is { } ms)
        {
            var years = p / 365.25;
            a = Math.Cbrt(ms * years * years); // Kepler's third law
            derived.Add("semiMajorAxis");
        }

        double? insolation = row.InsolationEarth is { } s && s >= 0 ? s : null;
        if (insolation is null && luminosity is { } l && a is { } au)
        {
            insolation = l / (au * au);
            derived.Add("insolation");
        }

        double? teq = Positive(row.EquilibriumTempK);
        if (teq is null && teff is { } tf && rStar is { } rr && a is { } ax)
        {
            teq = tf * Math.Sqrt(rr * Units.AuPerSolarRadius / (2 * ax)) * Math.Pow(1 - Units.AssumedBondAlbedo, 0.25);
            derived.Add("equilibriumTemperature");
        }

        var eccentricity = row.Eccentricity is { } e && e >= 0 && e < 1 ? e : (double?)null;
        var distance = Positive(row.DistanceParsecs);

        var star = new NormalizedStar(
            row.HostName.Trim(), Clean(row.SpectralType), teff, rStar, mStar, Round(luminosity), row.StellarMetallicity,
            distance, row.RightAscensionDeg, row.DeclinationDeg, row.StarsInSystem, row.PlanetsInSystem);

        return new NormalizedPlanet(
            row.PlanetName.Trim(), star, Clean(row.DiscoveryMethod), row.DiscoveryYear, Clean(row.DiscoveryFacility),
            new PlanetMeasurements(Round(radius), Round(mass), period, Round(a), eccentricity, Round(teq), Round(insolation), distance),
            derived, row.RowUpdatedAt);
    }

    private static double? Positive(double? v) => v is { } x && double.IsFinite(x) && x > 0 ? x : null;
    private static double? Round(double? v) => v is null ? null : Math.Round(v.Value, 6);
    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
