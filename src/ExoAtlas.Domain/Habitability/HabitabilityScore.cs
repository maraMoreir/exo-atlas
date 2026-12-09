namespace ExoAtlas.Domain.Habitability;

/// <summary>
/// Educational, heuristic habitability index (0–100). It is NOT a scientific habitability probability.
/// When a critical variable group is missing the score is explicitly <see cref="HabitabilityClass.InsufficientData"/>
/// and <see cref="Value"/> is null, instead of silently defaulting to zero.
/// </summary>
public sealed record HabitabilityScore
{
    public const double HighThreshold = 75;
    public const double ModerateThreshold = 45;

    private HabitabilityScore(
        double? value,
        HabitabilityClass @class,
        double? temperatureComponent,
        double? energyComponent,
        double? sizeComponent,
        IReadOnlyList<string> missingFields)
    {
        Value = value;
        Class = @class;
        TemperatureComponent = temperatureComponent;
        EnergyComponent = energyComponent;
        SizeComponent = sizeComponent;
        MissingFields = missingFields;
    }

    /// <summary>0–100, or null when data is insufficient.</summary>
    public double? Value { get; }

    public HabitabilityClass Class { get; }

    public string Label => Class.Label;

    /// <summary>0–1 sub-score from equilibrium temperature.</summary>
    public double? TemperatureComponent { get; }

    /// <summary>0–1 sub-score from stellar flux (measured, or derived from luminosity and orbital distance).</summary>
    public double? EnergyComponent { get; }

    /// <summary>0–1 sub-score from radius (preferred) or mass relative to Earth.</summary>
    public double? SizeComponent { get; }

    /// <summary>Variables that were missing; for InsufficientData these explain why.</summary>
    public IReadOnlyList<string> MissingFields { get; }

    public bool IsInsufficient => Class == HabitabilityClass.InsufficientData;

    public static HabitabilityScore Insufficient(IEnumerable<string> missingFields, double? temperature = null, double? energy = null, double? size = null) =>
        new(null, HabitabilityClass.InsufficientData, temperature, energy, size, [.. missingFields]);

    public static HabitabilityScore FromComponents(double? temperature, double? energy, double size, IEnumerable<string> missingFields)
    {
        if (temperature is null && energy is null)
            throw new ArgumentException("At least one thermal component is required.");

        // Thermal weight 0.7 split between the available thermal components; size weight 0.3.
        const double thermalWeight = 0.7, sizeWeight = 0.3;
        double thermal = (temperature, energy) switch
        {
            ({ } t, { } e) => (t + e) / 2,
            ({ } t, null) => t,
            (null, { } e) => e,
            _ => 0,
        };
        var value = Math.Round(100 * (thermalWeight * thermal + sizeWeight * size), 1);
        var @class = value >= HighThreshold ? HabitabilityClass.High
            : value >= ModerateThreshold ? HabitabilityClass.Moderate
            : HabitabilityClass.Low;
        return new(value, @class, Round(temperature), Round(energy), Round(size), [.. missingFields]);
    }

    /// <summary>Rehydrates a score persisted in the read model.</summary>
    public static HabitabilityScore Restore(double? value, HabitabilityClass @class, double? temperature, double? energy, double? size, string? missingCsv) =>
        new(value, @class, temperature, energy, size,
            string.IsNullOrEmpty(missingCsv) ? [] : missingCsv.Split(',', StringSplitOptions.RemoveEmptyEntries));

    private static double? Round(double? v) => v is null ? null : Math.Round(v.Value, 3);
}
