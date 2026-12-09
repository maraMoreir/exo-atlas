namespace ExoAtlas.Domain.Comparison;

/// <summary>A ratio against Earth and Jupiter. Null when the underlying measurement is missing.</summary>
public sealed record RatioPair(double? VsEarth, double? VsJupiter)
{
    public static RatioPair Of(double? value, double earth, double jupiter) =>
        value is { } v ? new(Math.Round(v / earth, 4), Math.Round(v / jupiter, 4)) : new(null, null);
}

/// <summary>Value object: ratios of radius, mass, orbital period and orbital distance vs Earth and Jupiter.</summary>
public sealed record ComparisonMetrics(RatioPair Radius, RatioPair Mass, RatioPair OrbitalPeriod, RatioPair SemiMajorAxis)
{
    public static ComparisonMetrics From(double? radiusEarth, double? massEarth, double? orbitalPeriodDays, double? semiMajorAxisAu)
    {
        var e = ReferenceBodies.Earth;
        var j = ReferenceBodies.Jupiter;
        return new(
            RatioPair.Of(radiusEarth, e.RadiusEarth, j.RadiusEarth),
            RatioPair.Of(massEarth, e.MassEarth, j.MassEarth),
            RatioPair.Of(orbitalPeriodDays, e.OrbitalPeriodDays, j.OrbitalPeriodDays),
            RatioPair.Of(semiMajorAxisAu, e.SemiMajorAxisAu, j.SemiMajorAxisAu));
    }
}
