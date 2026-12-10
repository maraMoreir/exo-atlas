namespace ExoAtlas.Infrastructure.Archive;

public sealed record ArchivePlanetRow
{
    public string? PlanetName { get; init; }
    public string? HostName { get; init; }
    public string? DiscoveryMethod { get; init; }
    public int? DiscoveryYear { get; init; }
    public string? DiscoveryFacility { get; init; }
    public double? OrbitalPeriodDays { get; init; }
    public double? SemiMajorAxisAu { get; init; }
    public double? Eccentricity { get; init; }
    public double? RadiusEarth { get; init; }
    public double? RadiusJupiter { get; init; }
    public double? MassEarth { get; init; }
    public double? MassJupiter { get; init; }
    public double? EquilibriumTempK { get; init; }
    public double? InsolationEarth { get; init; }
    public string? SpectralType { get; init; }
    public double? StellarTeffK { get; init; }
    public double? StellarRadiusSun { get; init; }
    public double? StellarMassSun { get; init; }
    public double? StellarLogLuminosity { get; init; }
    public double? StellarMetallicity { get; init; }
    public double? DistanceParsecs { get; init; }
    public double? RightAscensionDeg { get; init; }
    public double? DeclinationDeg { get; init; }
    public int? StarsInSystem { get; init; }
    public int? PlanetsInSystem { get; init; }
    public DateTimeOffset? RowUpdatedAt { get; init; }

    public static readonly string[] TapColumns =
    [
        "pl_name", "hostname", "discoverymethod", "disc_year", "disc_facility",
        "pl_orbper", "pl_orbsmax", "pl_orbeccen", "pl_rade", "pl_radj", "pl_bmasse", "pl_bmassj",
        "pl_eqt", "pl_insol", "st_spectype", "st_teff", "st_rad", "st_mass", "st_lum", "st_met",
        "sy_dist", "ra", "dec", "sy_snum", "sy_pnum",
    ];
}
