using System.Globalization;
using ExoAtlas.Domain;
using ExoAtlas.Domain.Habitability;
using ExoAtlas.Domain.Planets;

namespace ExoAtlas.Infrastructure.Queries;

public static class ComparisonService
{
    private const string ExoplanetKind = "exoplanet";
    private const string ReferenceKind = "reference";
    private const double LogScaleFloor = 0.05;

    private sealed record ComparedBody(
        string Id,
        string Name,
        string Kind,
        double? RadiusEarth,
        double? MassEarth,
        double? OrbitalPeriodDays,
        double? SemiMajorAxisAu,
        double? EquilibriumTempK,
        double? InsolationEarth,
        double? HabitabilityScore);

    private sealed record MetricDefinition(
        string Key,
        string Label,
        string Unit,
        bool UsesLogScale,
        Func<ComparedBody, double?> SelectValue,
        double? EarthValue);

    private static readonly MetricDefinition[] Metrics =
    [
        new("radius", "Raio", "R⊕", false, body => body.RadiusEarth, ReferenceBodies.Earth.RadiusEarth),
        new("mass", "Massa", "M⊕", true, body => body.MassEarth, ReferenceBodies.Earth.MassEarth),
        new("orbitalPeriod", "Período orbital", "dias", true, body => body.OrbitalPeriodDays, ReferenceBodies.Earth.OrbitalPeriodDays),
        new("semiMajorAxis", "Semi-eixo maior", "UA", true, body => body.SemiMajorAxisAu, ReferenceBodies.Earth.SemiMajorAxisAu),
        new("equilibriumTemperature", "Temperatura de equilíbrio", "K", false, body => body.EquilibriumTempK, ReferenceBodies.Earth.EquilibriumTempK),
        new("insolation", "Fluxo estelar", "S⊕", true, body => body.InsolationEarth, ReferenceBodies.Earth.InsolationEarth),
        new("habitability", "Índice de habitabilidade", "0-100", false, body => body.HabitabilityScore, null),
    ];

    public static CompareResult Build(IReadOnlyList<Exoplanet> planets, bool includeEarth, bool includeJupiter)
    {
        var bodies = new List<ComparedBody>();
        if (includeEarth) bodies.Add(FromReference(ReferenceBodies.Earth));
        bodies.AddRange(planets.Select(FromExoplanet));
        if (includeJupiter) bodies.Add(FromReference(ReferenceBodies.Jupiter));

        var metrics = new List<CompareMetric>(Metrics.Length);
        var matrix = new List<IReadOnlyList<double?>>(Metrics.Length);
        foreach (var metric in Metrics)
        {
            var rawValues = bodies.Select(metric.SelectValue).ToList();
            var normalizedValues = Normalize(rawValues, metric.UsesLogScale);
            var values = bodies
                .Select((body, bodyIndex) => new CompareValue(
                    body.Id,
                    rawValues[bodyIndex],
                    RatioToEarth(rawValues[bodyIndex], metric.EarthValue),
                    normalizedValues[bodyIndex]))
                .ToList();

            metrics.Add(new CompareMetric(metric.Key, metric.Label, metric.Unit, metric.UsesLogScale ? "log" : "linear", values));
            matrix.Add(normalizedValues);
        }

        var comparedBodies = bodies.Select(body => new CompareBody(body.Id, body.Name, body.Kind)).ToList();
        return new CompareResult(comparedBodies, metrics, matrix);
    }

    /// <summary>
    /// Linear metrics: value / max. Log metrics (spanning orders of magnitude): min–max on log10, mapped to 0.05–1
    /// so the smallest bar stays visible. Unknown values stay null.
    /// </summary>
    internal static List<double?> Normalize(IReadOnlyList<double?> rawValues, bool useLogScale)
    {
        var positiveValues = rawValues.OfType<double>().Where(value => value > 0).ToList();
        if (positiveValues.Count == 0)
            return rawValues.Select(_ => (double?)null).ToList();

        return useLogScale ? NormalizeLog(rawValues, positiveValues) : NormalizeLinear(rawValues);
    }

    private static List<double?> NormalizeLinear(IReadOnlyList<double?> rawValues)
    {
        var maximum = rawValues.OfType<double>().Max();
        return rawValues
            .Select(value => value is { } knownValue ? (double?)(maximum == 0 ? 0 : Math.Round(knownValue / maximum, 4)) : null)
            .ToList();
    }

    private static List<double?> NormalizeLog(IReadOnlyList<double?> rawValues, List<double> positiveValues)
    {
        var logMinimum = Math.Log10(positiveValues.Min());
        var logMaximum = Math.Log10(positiveValues.Max());
        var logRange = logMaximum - logMinimum;

        return rawValues
            .Select(value => value is { } knownValue && knownValue > 0
                ? (double?)(logRange < 1e-9 ? 1 : Math.Round(LogScaleFloor + (1 - LogScaleFloor) * (Math.Log10(knownValue) - logMinimum) / logRange, 4))
                : null)
            .ToList();
    }

    private static double? RatioToEarth(double? value, double? earthValue) =>
        value is { } knownValue && earthValue is { } knownEarthValue ? Math.Round(knownValue / knownEarthValue, 4) : null;

    private static ComparedBody FromExoplanet(Exoplanet planet) => new(
        planet.Id.ToString(CultureInfo.InvariantCulture), planet.Name, ExoplanetKind,
        planet.RadiusEarth, planet.MassEarth, planet.OrbitalPeriodDays, planet.SemiMajorAxisAu,
        planet.EquilibriumTempK, planet.InsolationEarth, planet.HabitabilityValue);

    private static ComparedBody FromReference(ReferenceBody reference)
    {
        var habitability = HabitabilityCalculator.Calculate(new HabitabilityInputs(
            reference.EquilibriumTempK, reference.InsolationEarth, reference.SemiMajorAxisAu, null, reference.RadiusEarth, reference.MassEarth));

        return new ComparedBody(
            reference.Id, reference.Name, ReferenceKind,
            reference.RadiusEarth, reference.MassEarth, reference.OrbitalPeriodDays, reference.SemiMajorAxisAu,
            reference.EquilibriumTempK, reference.InsolationEarth, habitability.Value);
    }
}
