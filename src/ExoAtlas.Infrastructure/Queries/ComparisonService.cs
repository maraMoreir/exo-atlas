using ExoAtlas.Domain;
using ExoAtlas.Domain.Habitability;
using ExoAtlas.Domain.Planets;

namespace ExoAtlas.Infrastructure.Queries;

/// <summary>Builds the normalized comparison matrix for 2–4 exoplanets plus optional Solar System baselines.</summary>
public static class ComparisonService
{
    private sealed record Body(string Id, string Name, string Kind, double? Radius, double? Mass, double? Period, double? A, double? Teq, double? Flux, double? Hab);

    private sealed record MetricDef(string Key, string Label, string Unit, bool Log, Func<Body, double?> Get, double? Earth);

    private static readonly MetricDef[] Metrics =
    [
        new("radius", "Raio", "R⊕", false, b => b.Radius, ReferenceBodies.Earth.RadiusEarth),
        new("mass", "Massa", "M⊕", true, b => b.Mass, ReferenceBodies.Earth.MassEarth),
        new("orbitalPeriod", "Período orbital", "dias", true, b => b.Period, ReferenceBodies.Earth.OrbitalPeriodDays),
        new("semiMajorAxis", "Semi-eixo maior", "UA", true, b => b.A, ReferenceBodies.Earth.SemiMajorAxisAu),
        new("equilibriumTemperature", "Temperatura de equilíbrio", "K", false, b => b.Teq, ReferenceBodies.Earth.EquilibriumTempK),
        new("insolation", "Fluxo estelar", "S⊕", true, b => b.Flux, ReferenceBodies.Earth.InsolationEarth),
        new("habitability", "Índice de habitabilidade", "0-100", false, b => b.Hab, null),
    ];

    public static CompareResult Build(IReadOnlyList<Exoplanet> planets, bool includeEarth, bool includeJupiter)
    {
        var bodies = new List<Body>();
        if (includeEarth) bodies.Add(FromReference(ReferenceBodies.Earth));
        bodies.AddRange(planets.Select(p => new Body(p.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), p.Name, "exoplanet",
            p.RadiusEarth, p.MassEarth, p.OrbitalPeriodDays, p.SemiMajorAxisAu, p.EquilibriumTempK, p.InsolationEarth, p.HabitabilityValue)));
        if (includeJupiter) bodies.Add(FromReference(ReferenceBodies.Jupiter));

        var metrics = new List<CompareMetric>(Metrics.Length);
        var matrix = new List<IReadOnlyList<double?>>(Metrics.Length);
        foreach (var m in Metrics)
        {
            var raw = bodies.Select(m.Get).ToList();
            var normalized = Normalize(raw, m.Log);
            var values = bodies.Select((b, i) => new CompareValue(
                b.Id, raw[i], raw[i] is { } v && m.Earth is { } e ? Math.Round(v / e, 4) : null, normalized[i])).ToList();
            metrics.Add(new CompareMetric(m.Key, m.Label, m.Unit, m.Log ? "log" : "linear", values));
            matrix.Add(normalized);
        }

        return new CompareResult(bodies.Select(b => new CompareBody(b.Id, b.Name, b.Kind)).ToList(), metrics, matrix);
    }

    private static Body FromReference(ReferenceBody r)
    {
        var hab = HabitabilityCalculator.Calculate(new HabitabilityInputs(r.EquilibriumTempK, r.InsolationEarth, r.SemiMajorAxisAu, null, r.RadiusEarth, r.MassEarth));
        return new Body(r.Id, r.Name, "reference", r.RadiusEarth, r.MassEarth, r.OrbitalPeriodDays, r.SemiMajorAxisAu, r.EquilibriumTempK, r.InsolationEarth, hab.Value);
    }

    /// <summary>
    /// Linear metrics: value / max. Log metrics (spanning orders of magnitude): min–max on log10, mapped to 0.05–1
    /// so the smallest bar remains visible. Nulls stay null.
    /// </summary>
    internal static List<double?> Normalize(IReadOnlyList<double?> raw, bool log)
    {
        var known = raw.Where(v => v is > 0).Select(v => v!.Value).ToList();
        if (known.Count == 0) return raw.Select(_ => (double?)null).ToList();

        if (!log)
        {
            var max = raw.Where(v => v is not null).Max(v => v!.Value);
            return raw.Select(v => v is { } x ? (double?)(max == 0 ? 0 : Math.Round(x / max, 4)) : null).ToList();
        }

        var lo = Math.Log10(known.Min());
        var hi = Math.Log10(known.Max());
        return raw.Select(v => v is { } x && x > 0
            ? (double?)(hi - lo < 1e-9 ? 1 : Math.Round(0.05 + 0.95 * (Math.Log10(x) - lo) / (hi - lo), 4))
            : null).ToList();
    }
}
