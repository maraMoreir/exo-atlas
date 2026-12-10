namespace ExoAtlas.Domain.Habitability;

/// <summary>
/// Educational, heuristic habitability index (0–100). It is NOT a scientific habitability probability.
/// When a critical variable group is missing the class is <see cref="HabitabilityClass.InsufficientData"/>
/// and <see cref="Value"/> is null, instead of silently defaulting to zero.
/// </summary>
public sealed record HabitabilityScore
{
    public const double HighThreshold = 75;
    public const double ModerateThreshold = 45;

    private const double ThermalWeight = 0.7;
    private const double SizeWeight = 0.3;

    private HabitabilityScore(
        double? value,
        HabitabilityClass habitabilityClass,
        double? temperatureComponent,
        double? insolationComponent,
        double? sizeComponent,
        IReadOnlyList<string> missingFields)
    {
        Value = value;
        Class = habitabilityClass;
        TemperatureComponent = temperatureComponent;
        InsolationComponent = insolationComponent;
        SizeComponent = sizeComponent;
        MissingFields = missingFields;
    }

    public double? Value { get; }

    public HabitabilityClass Class { get; }

    public string Label => Class.Label;

    public double? TemperatureComponent { get; }

    public double? InsolationComponent { get; }

    public double? SizeComponent { get; }

    public IReadOnlyList<string> MissingFields { get; }

    public bool IsInsufficient => Class == HabitabilityClass.InsufficientData;

    public static HabitabilityScore Insufficient(
        IEnumerable<string> missingFields,
        double? temperatureComponent = null,
        double? insolationComponent = null,
        double? sizeComponent = null) =>
        new(null, HabitabilityClass.InsufficientData, temperatureComponent, insolationComponent, sizeComponent, [.. missingFields]);

    public static HabitabilityScore FromComponents(
        double? temperatureComponent,
        double? insolationComponent,
        double sizeComponent,
        IEnumerable<string> missingFields)
    {
        double thermalComponent = (temperatureComponent, insolationComponent) switch
        {
            ({ } temperature, { } insolation) => (temperature + insolation) / 2,
            ({ } temperature, null) => temperature,
            (null, { } insolation) => insolation,
            _ => throw new ArgumentException("At least one thermal component is required."),
        };

        var value = Math.Round(100 * (ThermalWeight * thermalComponent + SizeWeight * sizeComponent), 1);
        var habitabilityClass = value >= HighThreshold ? HabitabilityClass.High
            : value >= ModerateThreshold ? HabitabilityClass.Moderate
            : HabitabilityClass.Low;

        return new(value, habitabilityClass, RoundComponent(temperatureComponent), RoundComponent(insolationComponent),
            RoundComponent(sizeComponent), [.. missingFields]);
    }

    public static HabitabilityScore Restore(
        double? value,
        HabitabilityClass habitabilityClass,
        double? temperatureComponent,
        double? insolationComponent,
        double? sizeComponent,
        string? missingFieldsCsv) =>
        new(value, habitabilityClass, temperatureComponent, insolationComponent, sizeComponent,
            string.IsNullOrEmpty(missingFieldsCsv) ? [] : missingFieldsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries));

    private static double? RoundComponent(double? component) =>
        component is { } knownComponent ? Math.Round(knownComponent, 3) : null;
}
