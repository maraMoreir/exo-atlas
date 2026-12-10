namespace ExoAtlas.Infrastructure.Archive;

/// <summary>Raw row of the NASA Exoplanet Archive "pscomppars" table, in the archive's own units. Every value may be null.</summary>
public sealed record ArchivePlanetRow
{
    public string? PlanetName { get; init; }          // pl_name
    public string? HostName { get; init; }            // hostname
    public string? DiscoveryMethod { get; init; }     // discoverymethod
    public int? DiscoveryYear { get; init; }          // disc_year
    public string? DiscoveryFacility { get; init; }   // disc_facility
    public double? OrbitalPeriodDays { get; init; }   // pl_orbper
    public double? SemiMajorAxisAu { get; init; }     // pl_orbsmax
    public double? Eccentricity { get; init; }        // pl_orbeccen
    public double? RadiusEarth { get; init; }         // pl_rade
    public double? RadiusJupiter { get; init; }       // pl_radj
    public double? MassEarth { get; init; }           // pl_bmasse
    public double? MassJupiter { get; init; }         // pl_bmassj
    public double? EquilibriumTempK { get; init; }    // pl_eqt
    public double? InsolationEarth { get; init; }     // pl_insol
    public string? SpectralType { get; init; }        // st_spectype
    public double? StellarTeffK { get; init; }        // st_teff
    public double? StellarRadiusSun { get; init; }    // st_rad
    public double? StellarMassSun { get; init; }      // st_mass
    public double? StellarLogLuminosity { get; init; }// st_lum (log10 L☉)
    public double? StellarMetallicity { get; init; }  // st_met
    public double? DistanceParsecs { get; init; }     // sy_dist
    public double? RightAscensionDeg { get; init; }   // ra
    public double? DeclinationDeg { get; init; }      // dec
    public int? StarsInSystem { get; init; }          // sy_snum
    public int? PlanetsInSystem { get; init; }        // sy_pnum
    public DateTimeOffset? RowUpdatedAt { get; init; }// rowupdate (only in local CSV exports; pscomppars has no such column)

    public static readonly string[] Columns =
    [
        "pl_name", "hostname", "discoverymethod", "disc_year", "disc_facility",
        "pl_orbper", "pl_orbsmax", "pl_orbeccen", "pl_rade", "pl_radj", "pl_bmasse", "pl_bmassj",
        "pl_eqt", "pl_insol", "st_spectype", "st_teff", "st_rad", "st_mass", "st_lum", "st_met",
        "sy_dist", "ra", "dec", "sy_snum", "sy_pnum",
    ];
}
