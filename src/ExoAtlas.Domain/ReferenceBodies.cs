namespace ExoAtlas.Domain;

/// <summary>A Solar System body used as a comparison baseline. Values are in the domain's canonical units.</summary>
public sealed record ReferenceBody(
    string Id,
    string Name,
    double RadiusEarth,
    double MassEarth,
    double OrbitalPeriodDays,
    double SemiMajorAxisAu,
    double EquilibriumTempK,
    double InsolationEarth);

public static class ReferenceBodies
{
    public static readonly ReferenceBody Earth = new("earth", "Earth", 1.0, 1.0, 365.256, 1.0, 255, 1.0);

    public static readonly ReferenceBody Jupiter = new(
        "jupiter", "Jupiter", Units.EarthRadiiPerJupiterRadius, Units.EarthMassesPerJupiterMass, 4332.59, 5.2038, 110, 0.0369);

    public static ReferenceBody? Find(string id) => id.Trim().ToLowerInvariant() switch
    {
        "earth" => Earth,
        "jupiter" => Jupiter,
        _ => null,
    };
}
