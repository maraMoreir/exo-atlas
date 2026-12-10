namespace ExoAtlas.Domain.Planets;

public class HostStar
{
    private const string KnownSpectralClasses = "OBAFGKMLTYDW";

    public int Id { get; set; }
    public required string Name { get; set; }
    public string SearchName { get; set; } = "";
    public string? SpectralType { get; set; }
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
        var firstLetter = char.ToUpperInvariant(spectralType.TrimStart()[0]);
        return KnownSpectralClasses.Contains(firstLetter) ? firstLetter.ToString() : null;
    }
}
