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
/// Converts archive rows to canonical units (R⊕, M⊕, days, AU, K, S⊕, pc, linear L☉). Physically impossible
/// values become null, and a few gaps are filled by well-known relations and listed in
/// <see cref="NormalizedPlanet.DerivedFields"/> so the UI can flag them as estimates.
/// </summary>
public static class PlanetNormalizer
{
    public static class DerivedField
    {
        public const string Radius = "radius";
        public const string Mass = "mass";
        public const string StellarLuminosity = "stellarLuminosity";
        public const string SemiMajorAxis = "semiMajorAxis";
        public const string Insolation = "insolation";
        public const string EquilibriumTemperature = "equilibriumTemperature";
    }

    public static NormalizedPlanet? Normalize(ArchivePlanetRow row)
    {
        if (string.IsNullOrWhiteSpace(row.PlanetName) || string.IsNullOrWhiteSpace(row.HostName))
            return null;

        var derivedFields = new List<string>();

        var radiusEarth = Positive(row.RadiusEarth);
        if (radiusEarth is null && Positive(row.RadiusJupiter) is { } radiusJupiter)
        {
            radiusEarth = radiusJupiter * Units.EarthRadiiPerJupiterRadius;
            derivedFields.Add(DerivedField.Radius);
        }

        var massEarth = Positive(row.MassEarth);
        if (massEarth is null && Positive(row.MassJupiter) is { } massJupiter)
        {
            massEarth = massJupiter * Units.EarthMassesPerJupiterMass;
            derivedFields.Add(DerivedField.Mass);
        }

        var starTemperatureK = Positive(row.StellarTeffK);
        var starRadiusSun = Positive(row.StellarRadiusSun);
        var starMassSun = Positive(row.StellarMassSun);
        var orbitalPeriodDays = Positive(row.OrbitalPeriodDays);

        double? luminositySun = row.StellarLogLuminosity is { } logLuminosity ? Math.Pow(10, logLuminosity) : null;
        if (luminositySun is null && starTemperatureK is { } temperatureK && starRadiusSun is { } radiusSun)
        {
            luminositySun = StefanBoltzmannLuminosity(radiusSun, temperatureK);
            derivedFields.Add(DerivedField.StellarLuminosity);
        }

        var semiMajorAxisAu = Positive(row.SemiMajorAxisAu);
        if (semiMajorAxisAu is null && orbitalPeriodDays is { } periodDays && starMassSun is { } massSun)
        {
            semiMajorAxisAu = KeplerSemiMajorAxis(periodDays, massSun);
            derivedFields.Add(DerivedField.SemiMajorAxis);
        }

        double? insolationEarth = row.InsolationEarth is { } measuredInsolation && measuredInsolation >= 0 ? measuredInsolation : null;
        if (insolationEarth is null && luminositySun is { } luminosity && semiMajorAxisAu is { } distanceAu)
        {
            insolationEarth = luminosity / (distanceAu * distanceAu);
            derivedFields.Add(DerivedField.Insolation);
        }

        var equilibriumTempK = Positive(row.EquilibriumTempK);
        if (equilibriumTempK is null && starTemperatureK is { } effectiveTempK && starRadiusSun is { } stellarRadius && semiMajorAxisAu is { } orbitAu)
        {
            equilibriumTempK = EquilibriumTemperature(effectiveTempK, stellarRadius, orbitAu);
            derivedFields.Add(DerivedField.EquilibriumTemperature);
        }

        double? eccentricity = row.Eccentricity is { } rawEccentricity && rawEccentricity is >= 0 and < 1 ? rawEccentricity : null;
        var distanceParsecs = Positive(row.DistanceParsecs);

        var star = new NormalizedStar(
            row.HostName.Trim(), Clean(row.SpectralType), starTemperatureK, starRadiusSun, starMassSun, Round(luminositySun),
            row.StellarMetallicity, distanceParsecs, row.RightAscensionDeg, row.DeclinationDeg, row.StarsInSystem, row.PlanetsInSystem);

        var measurements = new PlanetMeasurements(
            Round(radiusEarth), Round(massEarth), orbitalPeriodDays, Round(semiMajorAxisAu), eccentricity,
            Round(equilibriumTempK), Round(insolationEarth), distanceParsecs);

        return new NormalizedPlanet(
            row.PlanetName.Trim(), star, Clean(row.DiscoveryMethod), row.DiscoveryYear, Clean(row.DiscoveryFacility),
            measurements, derivedFields, row.RowUpdatedAt);
    }

    private static double StefanBoltzmannLuminosity(double radiusSun, double effectiveTempK) =>
        radiusSun * radiusSun * Math.Pow(effectiveTempK / Units.SolarEffectiveTempK, 4);

    private static double KeplerSemiMajorAxis(double orbitalPeriodDays, double starMassSun)
    {
        var periodYears = orbitalPeriodDays / Units.DaysPerJulianYear;
        return Math.Cbrt(starMassSun * periodYears * periodYears);
    }

    private static double EquilibriumTemperature(double effectiveTempK, double starRadiusSun, double semiMajorAxisAu) =>
        effectiveTempK
        * Math.Sqrt(starRadiusSun * Units.AuPerSolarRadius / (2 * semiMajorAxisAu))
        * Math.Pow(1 - Units.AssumedBondAlbedo, 0.25);

    private static double? Positive(double? value) =>
        value is { } number && double.IsFinite(number) && number > 0 ? number : null;

    private static double? Round(double? value) =>
        value is { } number ? Math.Round(number, 6) : null;

    private static string? Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
