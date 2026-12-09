using System.Text;
using ExoAtlas.Domain;
using ExoAtlas.Infrastructure.Archive;

namespace ExoAtlas.Tests;

public class NormalizationTests
{
    [Fact]
    public void Jupiter_units_are_converted_and_flagged_as_derived()
    {
        var p = PlanetNormalizer.Normalize(new ArchivePlanetRow { PlanetName = "X b", HostName = "X", RadiusJupiter = 1, MassJupiter = 2 })!;
        Assert.Equal(Units.EarthRadiiPerJupiterRadius, p.Measurements.RadiusEarth);
        Assert.Equal(2 * Units.EarthMassesPerJupiterMass, p.Measurements.MassEarth);
        Assert.Contains("radius", p.DerivedFields);
        Assert.Contains("mass", p.DerivedFields);
    }

    [Fact]
    public void Earth_units_win_over_jupiter_units()
    {
        var p = PlanetNormalizer.Normalize(new ArchivePlanetRow { PlanetName = "X b", HostName = "X", RadiusEarth = 1.5, RadiusJupiter = 9 })!;
        Assert.Equal(1.5, p.Measurements.RadiusEarth);
        Assert.DoesNotContain("radius", p.DerivedFields);
    }

    [Fact]
    public void Log_luminosity_becomes_linear_and_fills_insolation()
    {
        var p = PlanetNormalizer.Normalize(new ArchivePlanetRow { PlanetName = "X b", HostName = "X", StellarLogLuminosity = 0, SemiMajorAxisAu = 2 })!;
        Assert.Equal(1, p.Star.LuminositySun);
        Assert.Equal(0.25, p.Measurements.InsolationEarth);
        Assert.Contains("insolation", p.DerivedFields);
    }

    [Fact]
    public void Semi_major_axis_and_temperature_are_derived_from_stellar_parameters()
    {
        // Sun-like star, 1-year orbit → a ≈ 1 AU, Teq ≈ 255 K with Earth albedo.
        var p = PlanetNormalizer.Normalize(new ArchivePlanetRow
        {
            PlanetName = "X b", HostName = "X", OrbitalPeriodDays = 365.25, StellarMassSun = 1, StellarRadiusSun = 1, StellarTeffK = 5772,
        })!;
        Assert.Equal(1.0, p.Measurements.SemiMajorAxisAu!.Value, 3);
        Assert.InRange(p.Measurements.EquilibriumTempK!.Value, 250, 260);
        Assert.Contains("semiMajorAxis", p.DerivedFields);
        Assert.Contains("equilibriumTemperature", p.DerivedFields);
    }

    [Fact]
    public void Invalid_values_become_null()
    {
        var p = PlanetNormalizer.Normalize(new ArchivePlanetRow { PlanetName = "X b", HostName = "X", RadiusEarth = -1, Eccentricity = 1.5, DistanceParsecs = 0 })!;
        Assert.Null(p.Measurements.RadiusEarth);
        Assert.Null(p.Measurements.Eccentricity);
        Assert.Null(p.Measurements.DistanceParsecs);
    }

    [Fact]
    public void Rows_without_identity_are_rejected()
    {
        Assert.Null(PlanetNormalizer.Normalize(new ArchivePlanetRow { PlanetName = "", HostName = "X" }));
        Assert.Null(PlanetNormalizer.Normalize(new ArchivePlanetRow { PlanetName = "X b", HostName = null }));
    }

    [Fact]
    public async Task Csv_reader_handles_quotes_comments_and_empty_values()
    {
        const string csv = """
            # comment line
            pl_name,hostname,disc_facility,pl_rade,pl_bmasse,rowupdate
            "Foo, b",Foo,"Big ""Quoted"" Telescope",1.5,,2024-02-03
            Bar b,Bar,"multi
            line",abc,2.0,
            """;
        var rows = new List<ArchivePlanetRow>();
        await foreach (var r in ArchiveCsvReader.ReadAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv))))
            rows.Add(r);

        Assert.Equal(2, rows.Count);
        Assert.Equal("Foo, b", rows[0].PlanetName);
        Assert.Equal("Big \"Quoted\" Telescope", rows[0].DiscoveryFacility);
        Assert.Equal(1.5, rows[0].RadiusEarth);
        Assert.Null(rows[0].MassEarth);
        Assert.Equal(new DateTimeOffset(2024, 2, 3, 0, 0, 0, TimeSpan.Zero), rows[0].RowUpdatedAt);
        Assert.Equal("multi\nline", rows[1].DiscoveryFacility);
        Assert.Null(rows[1].RadiusEarth); // "abc" is not a number → null, row kept
        Assert.Equal(2.0, rows[1].MassEarth);
    }

    [Fact]
    public void Tap_query_is_a_full_refresh_without_rowupdate()
    {
        // pscomppars has no rowupdate column (the archive answers ORA-00904 if it is requested).
        var q = NasaExoplanetArchiveClient.BuildQuery("pscomppars", new DateTimeOffset(2025, 1, 2, 0, 0, 0, TimeSpan.Zero));
        Assert.StartsWith("select pl_name,hostname,", q);
        Assert.EndsWith("from pscomppars order by pl_name", q);
        Assert.DoesNotContain("rowupdate", q);
    }
}
