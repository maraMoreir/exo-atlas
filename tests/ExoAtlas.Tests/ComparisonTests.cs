using ExoAtlas.Domain;
using ExoAtlas.Domain.Comparison;
using ExoAtlas.Infrastructure.Queries;

namespace ExoAtlas.Tests;

public class ComparisonTests
{
    [Fact]
    public void Ratios_against_earth_and_jupiter()
    {
        var metrics = ComparisonMetrics.From(Units.EarthRadiiPerJupiterRadius, 317.83, 365.256, null);
        Assert.Equal(Units.EarthRadiiPerJupiterRadius, metrics.Radius.VsEarth!.Value, 3);
        Assert.Equal(1, metrics.Radius.VsJupiter);
        Assert.Equal(1, metrics.Mass.VsJupiter);
        Assert.Equal(1, metrics.OrbitalPeriod.VsEarth);
        Assert.Null(metrics.SemiMajorAxis.VsEarth);
        Assert.Null(metrics.SemiMajorAxis.VsJupiter);
    }

    [Fact]
    public void Linear_normalization_divides_by_max_and_keeps_nulls()
    {
        var normalized = ComparisonService.Normalize([1.0, 2.0, null, 4.0], useLogScale: false);
        Assert.Equal([0.25, 0.5, null, 1.0], normalized);
    }

    [Fact]
    public void Log_normalization_maps_min_to_floor_and_max_to_one()
    {
        var normalized = ComparisonService.Normalize([1.0, 10.0, 100.0], useLogScale: true);
        Assert.Equal(0.05, normalized[0]);
        Assert.Equal(0.525, normalized[1]);
        Assert.Equal(1.0, normalized[2]);
    }

    [Fact]
    public void All_unknown_stays_unknown()
    {
        Assert.All(ComparisonService.Normalize([null, null], useLogScale: true), Assert.Null);
    }
}
