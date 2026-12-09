namespace ExoAtlas.Domain.Habitability;

/// <summary>
/// Heuristic used by <see cref="HabitabilityScore"/>.
/// Critical variable groups:
///   thermal = equilibrium temperature OR stellar flux (flux may be derived from luminosity / a²);
///   size    = radius OR mass.
/// If either group is completely missing the result is "Insufficient Data".
/// </summary>
public static class HabitabilityCalculator
{
    // Temperature (K): full score within a temperate band; linear decay to zero outside it.
    private static readonly Plateau TemperatureBand = new(150, 200, 300, 400);

    // Stellar flux (S⊕), evaluated on log10 scale. Plateau ≈ conservative habitable zone.
    private static readonly Plateau FluxBandLog = new(Math.Log10(0.10), Math.Log10(0.36), Math.Log10(1.11), Math.Log10(3.0));

    // Radius (R⊕): rocky planets; decays towards mini-Neptunes.
    private static readonly Plateau RadiusBand = new(0.2, 0.5, 1.6, 2.5);

    // Mass (M⊕): fallback when radius is unknown.
    private static readonly Plateau MassBand = new(0.02, 0.1, 5.0, 10.0);

    public static HabitabilityScore Calculate(HabitabilityInputs input)
    {
        var missing = new List<string>();

        double? temperature = input.EquilibriumTempK is { } teq && teq > 0 ? TemperatureBand.Evaluate(teq) : null;
        if (temperature is null) missing.Add("equilibriumTemperature");

        var flux = input.InsolationEarth ?? DeriveInsolation(input.StellarLuminositySun, input.SemiMajorAxisAu);
        double? energy = flux is { } s && s > 0 ? FluxBandLog.Evaluate(Math.Log10(s)) : null;
        if (energy is null) missing.Add("stellarFlux");

        double? size = input.RadiusEarth is { } r && r > 0 ? RadiusBand.Evaluate(r)
            : input.MassEarth is { } m && m > 0 ? MassBand.Evaluate(m)
            : null;
        if (input.RadiusEarth is null) missing.Add("radius");
        if (input.MassEarth is null) missing.Add("mass");

        if ((temperature is null && energy is null) || size is null)
            return HabitabilityScore.Insufficient(missing, temperature, energy, size);

        return HabitabilityScore.FromComponents(temperature, energy, size.Value, missing);
    }

    /// <summary>Stellar flux relative to Earth: S = L / a² (L in L☉, a in AU).</summary>
    public static double? DeriveInsolation(double? luminositySun, double? semiMajorAxisAu) =>
        luminositySun is { } l && semiMajorAxisAu is { } a && l > 0 && a > 0 ? l / (a * a) : null;

    private readonly record struct Plateau(double ZeroLow, double FullLow, double FullHigh, double ZeroHigh)
    {
        public double Evaluate(double x)
        {
            if (x <= ZeroLow || x >= ZeroHigh) return 0;
            if (x < FullLow) return (x - ZeroLow) / (FullLow - ZeroLow);
            if (x > FullHigh) return (ZeroHigh - x) / (ZeroHigh - FullHigh);
            return 1;
        }
    }
}
