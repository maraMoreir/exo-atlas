using ExoAtlas.Domain;
using ExoAtlas.Domain.Habitability;

namespace ExoAtlas.Tests;

public class HabitabilityTests
{
    [Fact]
    public void Earth_like_planet_scores_high()
    {
        var earth = ReferenceBodies.Earth;
        var score = HabitabilityCalculator.Calculate(new(earth.EquilibriumTempK, earth.InsolationEarth, 1, 1, 1, 1));
        Assert.Equal(HabitabilityClass.High, score.Class);
        Assert.Equal(100, score.Value);
        Assert.Empty(score.MissingFields);
    }

    [Fact]
    public void Hot_jupiter_scores_low()
    {
        var score = HabitabilityCalculator.Calculate(new(1459, 900, 0.047, 1.6, 15.6, 232));
        Assert.Equal(HabitabilityClass.Low, score.Class);
        Assert.Equal(0, score.Value);
    }

    [Fact]
    public void Missing_thermal_variables_is_insufficient_data()
    {
        var score = HabitabilityCalculator.Calculate(new(null, null, null, null, 1.1, null));
        Assert.Equal(HabitabilityClass.InsufficientData, score.Class);
        Assert.Equal("Insufficient Data", score.Label);
        Assert.Null(score.Value);
        Assert.Contains("equilibriumTemperature", score.MissingFields);
        Assert.Contains("insolation", score.MissingFields);
    }

    [Fact]
    public void Missing_size_variables_is_insufficient_data()
    {
        var score = HabitabilityCalculator.Calculate(new(255, 1, 1, 1, null, null));
        Assert.True(score.IsInsufficient);
        Assert.Contains("radius", score.MissingFields);
        Assert.Contains("mass", score.MissingFields);
    }

    [Fact]
    public void Insolation_is_derived_from_luminosity_and_orbit_when_missing()
    {
        var score = HabitabilityCalculator.Calculate(new(null, null, 1.0, 1.0, 1.0, null));
        Assert.Equal(HabitabilityClass.High, score.Class);
        Assert.Equal(1, score.InsolationComponent);
        Assert.Null(score.TemperatureComponent);
    }

    [Fact]
    public void Mass_is_used_when_radius_is_unknown()
    {
        var score = HabitabilityCalculator.Calculate(new(234, 0.65, null, null, null, 1.07));
        Assert.NotNull(score.SizeComponent);
        Assert.NotEqual(HabitabilityClass.InsufficientData, score.Class);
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
        Assert.True(HabitabilityClassExtensions.TryParseLoose(text, out var parsedClass));
        Assert.Equal(expected, parsedClass);
    }
}
