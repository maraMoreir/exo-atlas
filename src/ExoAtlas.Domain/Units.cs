namespace ExoAtlas.Domain;

public static class Units
{
    public const double EarthRadiiPerJupiterRadius = 11.209;
    public const double EarthMassesPerJupiterMass = 317.83;
    public const double LightYearsPerParsec = 3.26156;
    public const double AssumedBondAlbedo = 0.3;
    public const double SolarEffectiveTempK = 5772;
    public const double AuPerSolarRadius = 0.00465047;
    public const double DaysPerJulianYear = 365.25;

    public static double? ToLightYears(double? distanceParsecs) =>
        distanceParsecs is { } parsecs ? Math.Round(parsecs * LightYearsPerParsec, 4) : null;
}
