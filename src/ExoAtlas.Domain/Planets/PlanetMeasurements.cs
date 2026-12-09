namespace ExoAtlas.Domain.Planets;

/// <summary>Planet measurements already normalized to canonical units (R⊕, M⊕, days, AU, K, S⊕, pc).</summary>
public sealed record PlanetMeasurements(
    double? RadiusEarth,
    double? MassEarth,
    double? OrbitalPeriodDays,
    double? SemiMajorAxisAu,
    double? Eccentricity,
    double? EquilibriumTempK,
    double? InsolationEarth,
    double? DistanceParsecs);
