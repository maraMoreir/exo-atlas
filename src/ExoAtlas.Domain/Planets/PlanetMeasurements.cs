namespace ExoAtlas.Domain.Planets;

public sealed record PlanetMeasurements(
    double? RadiusEarth,
    double? MassEarth,
    double? OrbitalPeriodDays,
    double? SemiMajorAxisAu,
    double? Eccentricity,
    double? EquilibriumTempK,
    double? InsolationEarth,
    double? DistanceParsecs);
