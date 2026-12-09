namespace ExoAtlas.Domain;

/// <summary>Physical constants used to normalize catalog values into the canonical units of the domain.</summary>
public static class Units
{
    /// <summary>1 Jupiter radius expressed in Earth radii (equatorial).</summary>
    public const double EarthRadiiPerJupiterRadius = 11.209;

    /// <summary>1 Jupiter mass expressed in Earth masses.</summary>
    public const double EarthMassesPerJupiterMass = 317.83;

    /// <summary>1 parsec expressed in light-years.</summary>
    public const double LightYearsPerParsec = 3.26156;

    /// <summary>Bond albedo assumed when equilibrium temperature has to be derived (Earth-like).</summary>
    public const double AssumedBondAlbedo = 0.3;

    /// <summary>Solar effective temperature, K.</summary>
    public const double SolarEffectiveTempK = 5772;

    /// <summary>1 solar radius in AU.</summary>
    public const double AuPerSolarRadius = 0.00465047;
}
