namespace ExoAtlas.Domain.Comparison;

public sealed record RatioPair(double? VsEarth, double? VsJupiter)
{
    public static RatioPair Of(double? value, double earthValue, double jupiterValue) =>
        value is { } knownValue
            ? new(Math.Round(knownValue / earthValue, 4), Math.Round(knownValue / jupiterValue, 4))
            : new(null, null);
}

public sealed record ComparisonMetrics(RatioPair Radius, RatioPair Mass, RatioPair OrbitalPeriod, RatioPair SemiMajorAxis)
{
    public static ComparisonMetrics From(double? radiusEarth, double? massEarth, double? orbitalPeriodDays, double? semiMajorAxisAu)
    {
        var earth = ReferenceBodies.Earth;
        var jupiter = ReferenceBodies.Jupiter;
        return new(
            RatioPair.Of(radiusEarth, earth.RadiusEarth, jupiter.RadiusEarth),
            RatioPair.Of(massEarth, earth.MassEarth, jupiter.MassEarth),
            RatioPair.Of(orbitalPeriodDays, earth.OrbitalPeriodDays, jupiter.OrbitalPeriodDays),
            RatioPair.Of(semiMajorAxisAu, earth.SemiMajorAxisAu, jupiter.SemiMajorAxisAu));
    }
}
