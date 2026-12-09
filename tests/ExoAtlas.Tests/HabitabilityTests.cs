using ExoAtlas.Domain;
using ExoAtlas.Domain.Habitability;

namespace ExoAtlas.Tests;

public class HabitabilityTests
{
    [Fact]
    public void Earth_like_planet_scores_high()
    {
        var e = ReferenceBodies.Earth;
        var s = HabitabilityCalculator.Calculate(new(e.EquilibriumTempK, e.InsolationEarth, 1, 1, 1, 1));
        Assert.Equal(HabitabilityClass.High, s.Class);
        Assert.Equal(100, s.Value);
        Assert.Empty(s.MissingFields);
    }

    [Fact]
    public void Hot_jupiter_scores_low()
    {
        var s = HabitabilityCalculator.Calculate(new(1459, 900, 0.047, 1.6, 15.6, 232));
        Assert.Equal(HabitabilityClass.Low, s.Class);
        Assert.Equal(0, s.Value);
    }

    [Fact]
    public void Missing_thermal_variables_is_insufficient_data()
    {
        var s = HabitabilityCalculator.Calculate(new(null, null, null, null, 1.1, null));
        Assert.Equal(HabitabilityClass.InsufficientData, s.Class);
        Assert.Equal("Insufficient Data", s.Label);
        Assert.Null(s.Value);
        Assert.Contains("equilibriumTemperature", s.MissingFields);
        Assert.Contains("stellarFlux", s.MissingFields);
    }

    [Fact]
    public void Missing_size_variables_is_insufficient_data()
    {
        var s = HabitabilityCalculator.Calculate(new(255, 1, 1, 1, null, null));
        Assert.True(s.IsInsufficient);
        Assert.Contains("radius", s.MissingFields);
        Assert.Contains("mass", s.MissingFields);
    }

    [Fact]
    public void Stellar_flux_is_derived_from_luminosity_and_orbit_when_missing()
    {
        // No temperature, no measured flux, but L and a are known → S = L/a² = 1.
        var s = HabitabilityCalculator.Calculate(new(null, null, 1.0, 1.0, 1.0, null));
        Assert.Equal(HabitabilityClass.High, s.Class);
        Assert.Equal(1, s.EnergyComponent);
        Assert.Null(s.TemperatureComponent);
    }

    [Fact]
    public void Mass_is_used_when_radius_is_unknown()
    {
        var s = HabitabilityCalculator.Calculate(new(234, 0.65, null, null, null, 1.07));
        Assert.NotNull(s.SizeComponent);
        Assert.NotEqual(HabitabilityClass.InsufficientData, s.Class);
    }

    [Fact]
    public void Label_extension_member_reads_naturally()
    {
        Assert.Equal("Insufficient Data", HabitabilityClass.InsufficientData.Label);
        Assert.Equal("Moderate", HabitabilityClass.Moderate.Label);
    }

    [Theory]
    [InlineData("insufficient data", HabitabilityClass.InsufficientData)]
    [InlineData("HIGH", HabitabilityClass.High)]
    [InlineData("Insufficient_Data", HabitabilityClass.InsufficientData)]
    public void Class_parsing_is_lenient(string text, HabitabilityClass expected)
    {
        Assert.True(HabitabilityClassExtensions.TryParseLoose(text, out var c));
        Assert.Equal(expected, c);
    }
}
