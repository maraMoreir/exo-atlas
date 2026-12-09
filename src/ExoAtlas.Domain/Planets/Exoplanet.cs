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
    /// <summary>Lower-cased name for case-insensitive search across providers.</summary>
    public string SearchName { get; set; } = "";
    public int HostStarId { get; set; }
    public HostStar HostStar { get; set; } = null!;

    public string? DiscoveryMethod { get; set; }
    public int? DiscoveryYear { get; set; }
    public string? DiscoveryFacility { get; set; }

    // Canonical measurements
    public double? RadiusEarth { get; private set; }
    public double? MassEarth { get; private set; }
    public double? OrbitalPeriodDays { get; private set; }
    public double? SemiMajorAxisAu { get; private set; }
    public double? Eccentricity { get; private set; }
    public double? EquilibriumTempK { get; private set; }
    public double? InsolationEarth { get; private set; }
    public double? DistanceParsecs { get; private set; }
    public double? DistanceLightYears { get; private set; }

    // Habitability (flattened HabitabilityScore)
    public double? HabitabilityValue { get; private set; }
    public HabitabilityClass HabitabilityClass { get; private set; }
    public double? HabitabilityTemperatureComponent { get; private set; }
    public double? HabitabilityEnergyComponent { get; private set; }
    public double? HabitabilitySizeComponent { get; private set; }
    public string? HabitabilityMissingFields { get; private set; }

    // Comparison (flattened ComparisonMetrics), ready for charts
    public double? RadiusVsEarth { get; private set; }
    public double? RadiusVsJupiter { get; private set; }
    public double? MassVsEarth { get; private set; }
    public double? MassVsJupiter { get; private set; }
    public double? PeriodVsEarth { get; private set; }
    public double? PeriodVsJupiter { get; private set; }
    public double? SemiMajorAxisVsEarth { get; private set; }
    public double? SemiMajorAxisVsJupiter { get; private set; }

    /// <summary>Comma-separated list of fields filled by derivation during import (e.g. "insolation,equilibriumTemperature").</summary>
    public string? DerivedFields { get; set; }

    /// <summary>Comma-separated media topic keys associated to this planet (see MediaTopics).</summary>
    public string? MediaTopics { get; set; }

    public DateTimeOffset? SourceUpdatedAt { get; set; }
    public DateTimeOffset ImportedAt { get; set; }

    /// <summary>Applies normalized measurements and recomputes every derived value (habitability, ratios, distance).</summary>
    public void ApplyMeasurements(PlanetMeasurements m, double? stellarLuminositySun)
    {
        RadiusEarth = m.RadiusEarth;
        MassEarth = m.MassEarth;
        OrbitalPeriodDays = m.OrbitalPeriodDays;
        SemiMajorAxisAu = m.SemiMajorAxisAu;
        Eccentricity = m.Eccentricity;
        EquilibriumTempK = m.EquilibriumTempK;
        InsolationEarth = m.InsolationEarth;
        DistanceParsecs = m.DistanceParsecs;
        DistanceLightYears = m.DistanceParsecs is { } pc ? Math.Round(pc * Units.LightYearsPerParsec, 4) : null;
        SearchName = Name.ToLowerInvariant();

        var score = HabitabilityCalculator.Calculate(new HabitabilityInputs(
            EquilibriumTempK, InsolationEarth, SemiMajorAxisAu, stellarLuminositySun, RadiusEarth, MassEarth));
        HabitabilityValue = score.Value;
        HabitabilityClass = score.Class;
        HabitabilityTemperatureComponent = score.TemperatureComponent;
        HabitabilityEnergyComponent = score.EnergyComponent;
        HabitabilitySizeComponent = score.SizeComponent;
        HabitabilityMissingFields = score.MissingFields.Count == 0 ? null : string.Join(',', score.MissingFields);

        var cmp = ComparisonMetrics.From(RadiusEarth, MassEarth, OrbitalPeriodDays, SemiMajorAxisAu);
        (RadiusVsEarth, RadiusVsJupiter) = (cmp.Radius.VsEarth, cmp.Radius.VsJupiter);
        (MassVsEarth, MassVsJupiter) = (cmp.Mass.VsEarth, cmp.Mass.VsJupiter);
        (PeriodVsEarth, PeriodVsJupiter) = (cmp.OrbitalPeriod.VsEarth, cmp.OrbitalPeriod.VsJupiter);
        (SemiMajorAxisVsEarth, SemiMajorAxisVsJupiter) = (cmp.SemiMajorAxis.VsEarth, cmp.SemiMajorAxis.VsJupiter);
    }

    public HabitabilityScore Habitability => HabitabilityScore.Restore(
        HabitabilityValue, HabitabilityClass, HabitabilityTemperatureComponent,
        HabitabilityEnergyComponent, HabitabilitySizeComponent, HabitabilityMissingFields);

    public ComparisonMetrics Comparison => new(
        new(RadiusVsEarth, RadiusVsJupiter),
        new(MassVsEarth, MassVsJupiter),
        new(PeriodVsEarth, PeriodVsJupiter),
        new(SemiMajorAxisVsEarth, SemiMajorAxisVsJupiter));

    public IReadOnlyList<string> MediaTopicList =>
        string.IsNullOrEmpty(MediaTopics) ? [] : MediaTopics.Split(',', StringSplitOptions.RemoveEmptyEntries);
}
