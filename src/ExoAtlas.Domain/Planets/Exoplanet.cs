using ExoAtlas.Domain.Comparison;
using ExoAtlas.Domain.Habitability;

namespace ExoAtlas.Domain.Planets;

/// <summary>
/// Read model for an exoplanet. Measurements, habitability and comparison ratios are stored flattened
/// (denormalized) so that list queries can filter and sort without joins or runtime calculation.
/// </summary>
public class Exoplanet
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string SearchName { get; set; } = "";
    public int HostStarId { get; set; }
    public HostStar HostStar { get; set; } = null!;

    public string? DiscoveryMethod { get; set; }
    public int? DiscoveryYear { get; set; }
    public string? DiscoveryFacility { get; set; }

    public double? RadiusEarth { get; private set; }
    public double? MassEarth { get; private set; }
    public double? OrbitalPeriodDays { get; private set; }
    public double? SemiMajorAxisAu { get; private set; }
    public double? Eccentricity { get; private set; }
    public double? EquilibriumTempK { get; private set; }
    public double? InsolationEarth { get; private set; }
    public double? DistanceParsecs { get; private set; }
    public double? DistanceLightYears { get; private set; }

    public double? HabitabilityValue { get; private set; }
    public HabitabilityClass HabitabilityClass { get; private set; }
    public double? HabitabilityTemperatureComponent { get; private set; }
    public double? HabitabilityInsolationComponent { get; private set; }
    public double? HabitabilitySizeComponent { get; private set; }
    public string? HabitabilityMissingFields { get; private set; }

    public double? RadiusVsEarth { get; private set; }
    public double? RadiusVsJupiter { get; private set; }
    public double? MassVsEarth { get; private set; }
    public double? MassVsJupiter { get; private set; }
    public double? PeriodVsEarth { get; private set; }
    public double? PeriodVsJupiter { get; private set; }
    public double? SemiMajorAxisVsEarth { get; private set; }
    public double? SemiMajorAxisVsJupiter { get; private set; }

    public string? DerivedFields { get; set; }

    public string? MediaTopics { get; set; }

    public DateTimeOffset? SourceUpdatedAt { get; set; }
    public DateTimeOffset ImportedAt { get; set; }

    public void ApplyMeasurements(PlanetMeasurements measurements, double? stellarLuminositySun)
    {
        RadiusEarth = measurements.RadiusEarth;
        MassEarth = measurements.MassEarth;
        OrbitalPeriodDays = measurements.OrbitalPeriodDays;
        SemiMajorAxisAu = measurements.SemiMajorAxisAu;
        Eccentricity = measurements.Eccentricity;
        EquilibriumTempK = measurements.EquilibriumTempK;
        InsolationEarth = measurements.InsolationEarth;
        DistanceParsecs = measurements.DistanceParsecs;
        DistanceLightYears = Units.ToLightYears(measurements.DistanceParsecs);
        SearchName = Name.ToLowerInvariant();

        var score = HabitabilityCalculator.Calculate(new HabitabilityInputs(
            EquilibriumTempK, InsolationEarth, SemiMajorAxisAu, stellarLuminositySun, RadiusEarth, MassEarth));
        HabitabilityValue = score.Value;
        HabitabilityClass = score.Class;
        HabitabilityTemperatureComponent = score.TemperatureComponent;
        HabitabilityInsolationComponent = score.InsolationComponent;
        HabitabilitySizeComponent = score.SizeComponent;
        HabitabilityMissingFields = score.MissingFields.Count == 0 ? null : string.Join(',', score.MissingFields);

        var comparison = ComparisonMetrics.From(RadiusEarth, MassEarth, OrbitalPeriodDays, SemiMajorAxisAu);
        (RadiusVsEarth, RadiusVsJupiter) = (comparison.Radius.VsEarth, comparison.Radius.VsJupiter);
        (MassVsEarth, MassVsJupiter) = (comparison.Mass.VsEarth, comparison.Mass.VsJupiter);
        (PeriodVsEarth, PeriodVsJupiter) = (comparison.OrbitalPeriod.VsEarth, comparison.OrbitalPeriod.VsJupiter);
        (SemiMajorAxisVsEarth, SemiMajorAxisVsJupiter) = (comparison.SemiMajorAxis.VsEarth, comparison.SemiMajorAxis.VsJupiter);
    }

    public HabitabilityScore Habitability => HabitabilityScore.Restore(
        HabitabilityValue, HabitabilityClass, HabitabilityTemperatureComponent,
        HabitabilityInsolationComponent, HabitabilitySizeComponent, HabitabilityMissingFields);

    public ComparisonMetrics Comparison => new(
        new(RadiusVsEarth, RadiusVsJupiter),
        new(MassVsEarth, MassVsJupiter),
        new(PeriodVsEarth, PeriodVsJupiter),
        new(SemiMajorAxisVsEarth, SemiMajorAxisVsJupiter));

    public IReadOnlyList<string> MediaTopicList =>
        string.IsNullOrEmpty(MediaTopics) ? [] : MediaTopics.Split(',', StringSplitOptions.RemoveEmptyEntries);
}
