namespace ExoAtlas.Domain.Habitability;

/// <summary>
/// Heuristic behind <see cref="HabitabilityScore"/>. It needs a thermal measurement (equilibrium temperature
/// or insolation, which may be derived from luminosity / a²) and a size measurement (radius or mass);
/// without either group the result is "Insufficient Data".
/// </summary>
public static class HabitabilityCalculator
{
    public static class Fields
    {
        public const string EquilibriumTemperature = "equilibriumTemperature";
        public const string Insolation = "insolation";
        public const string Radius = "radius";
        public const string Mass = "mass";
    }

    private static readonly Plateau TemperatureBandK = new(150, 200, 300, 400);
    private static readonly Plateau InsolationBandLog10 = new(Math.Log10(0.10), Math.Log10(0.36), Math.Log10(1.11), Math.Log10(3.0));
    private static readonly Plateau RadiusBandEarth = new(0.2, 0.5, 1.6, 2.5);
    private static readonly Plateau MassBandEarth = new(0.02, 0.1, 5.0, 10.0);

    public static HabitabilityScore Calculate(HabitabilityInputs input)
    {
        var missingFields = new List<string>();

        double? temperatureComponent = input.EquilibriumTempK is { } temperatureK && temperatureK > 0
            ? TemperatureBandK.Evaluate(temperatureK)
            : null;
        if (temperatureComponent is null) missingFields.Add(Fields.EquilibriumTemperature);

        var insolation = input.InsolationEarth ?? DeriveInsolation(input.StellarLuminositySun, input.SemiMajorAxisAu);
        double? insolationComponent = insolation is { } knownInsolation && knownInsolation > 0
            ? InsolationBandLog10.Evaluate(Math.Log10(knownInsolation))
            : null;
        if (insolationComponent is null) missingFields.Add(Fields.Insolation);

        double? sizeComponent = input.RadiusEarth is { } radius && radius > 0 ? RadiusBandEarth.Evaluate(radius)
            : input.MassEarth is { } mass && mass > 0 ? MassBandEarth.Evaluate(mass)
            : null;
        if (input.RadiusEarth is null) missingFields.Add(Fields.Radius);
        if (input.MassEarth is null) missingFields.Add(Fields.Mass);

        var hasThermalData = temperatureComponent is not null || insolationComponent is not null;
        if (!hasThermalData || sizeComponent is null)
            return HabitabilityScore.Insufficient(missingFields, temperatureComponent, insolationComponent, sizeComponent);

        return HabitabilityScore.FromComponents(temperatureComponent, insolationComponent, sizeComponent.Value, missingFields);
    }

    /// <summary>Insolation relative to Earth: S = L / a² (L in L☉, a in AU).</summary>
    public static double? DeriveInsolation(double? luminositySun, double? semiMajorAxisAu) =>
        luminositySun is { } luminosity && semiMajorAxisAu is { } distanceAu && luminosity > 0 && distanceAu > 0
            ? luminosity / (distanceAu * distanceAu)
            : null;

    private readonly record struct Plateau(double ZeroLow, double FullLow, double FullHigh, double ZeroHigh)
    {
        public double Evaluate(double value)
        {
            if (value <= ZeroLow || value >= ZeroHigh) return 0;
            if (value < FullLow) return (value - ZeroLow) / (FullLow - ZeroLow);
            if (value > FullHigh) return (ZeroHigh - value) / (ZeroHigh - FullHigh);
            return 1;
        }
    }
}
