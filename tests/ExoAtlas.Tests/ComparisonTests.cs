using ExoAtlas.Domain;
using ExoAtlas.Domain.Comparison;
using ExoAtlas.Infrastructure.Queries;

namespace ExoAtlas.Tests;

public class ComparisonTests
{
    [Fact]
    public void Ratios_against_earth_and_jupiter()
    {
        var m = ComparisonMetrics.From(Units.EarthRadiiPerJupiterRadius, 317.83, 365.256, null);
        Assert.Equal(Units.EarthRadiiPerJupiterRadius, m.Radius.VsEarth!.Value, 3);
        Assert.Equal(1, m.Radius.VsJupiter);
        Assert.Equal(1, m.Mass.VsJupiter);
        Assert.Equal(1, m.OrbitalPeriod.VsEarth);
        Assert.Null(m.SemiMajorAxis.VsEarth);
        Assert.Null(m.SemiMajorAxis.VsJupiter);
    }

    [Fact]
    public void Linear_normalization_divides_by_max_and_keeps_nulls()
    {
        var n = ComparisonService.Normalize([1.0, 2.0, null, 4.0], log: false);
        Assert.Equal([0.25, 0.5, null, 1.0], n);
    }

    [Fact]
    public void Log_normalization_maps_min_to_floor_and_max_to_one()
    {
        var n = ComparisonService.Normalize([1.0, 10.0, 100.0], log: true);
        Assert.Equal(0.05, n[0]);
        Assert.Equal(0.525, n[1]);
        Assert.Equal(1.0, n[2]);
    }

    [Fact]
    public void All_unknown_stays_unknown()
    {
        Assert.All(ComparisonService.Normalize([null, null], log: true), Assert.Null);
    }
}
