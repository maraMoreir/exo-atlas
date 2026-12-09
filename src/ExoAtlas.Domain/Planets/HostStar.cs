namespace ExoAtlas.Domain.Planets;

/// <summary>Read model for a host star. Units: K, R☉, M☉, L☉ (linear), pc / ly.</summary>
public class HostStar
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? SpectralType { get; set; }
    /// <summary>First letter of the spectral type (O, B, A, F, G, K, M…), used for filtering.</summary>
    public string? SpectralClass { get; set; }
    public double? EffectiveTempK { get; set; }
    public double? RadiusSun { get; set; }
    public double? MassSun { get; set; }
    public double? LuminositySun { get; set; }
    public double? Metallicity { get; set; }
    public double? DistanceParsecs { get; set; }
    public double? DistanceLightYears { get; set; }
    public double? RightAscensionDeg { get; set; }
    public double? DeclinationDeg { get; set; }
    public int? StarsInSystem { get; set; }
    public int? PlanetsInSystem { get; set; }

    public List<Exoplanet> Planets { get; set; } = [];

    public static string? SpectralClassOf(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType)) return null;
        var c = char.ToUpperInvariant(spectralType.TrimStart()[0]);
        return "OBAFGKMLTYDW".Contains(c) ? c.ToString() : null;
    }
}
