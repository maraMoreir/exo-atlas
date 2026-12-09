using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace ExoAtlas.Infrastructure.Archive;

/// <summary>
/// Streams archive CSV rows one by one (constant memory, works for a network response or a large local file).
/// Unknown/empty/unparseable values become null instead of failing the row.
/// </summary>
public static class ArchiveCsvReader
{
    public static async IAsyncEnumerable<ArchivePlanetRow> ReadAsync(Stream stream, [EnumeratorCancellation] CancellationToken ct = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 64 * 1024);
        var csv = new CsvLineReader(reader);
        var header = await csv.ReadRecordAsync(ct);
        if (header is null) yield break;
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Count; i++) index.TryAdd(header[i].Trim(), i);

        while (await csv.ReadRecordAsync(ct) is { } f)
        {
            string? S(string col) => index.TryGetValue(col, out var i) && i < f.Count && !string.IsNullOrWhiteSpace(f[i]) ? f[i].Trim() : null;
            double? D(string col) => double.TryParse(S(col), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d) ? d : null;
            int? I(string col) => int.TryParse(S(col), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
            DateTimeOffset? T(string col) => DateTimeOffset.TryParse(S(col), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var t) ? t : null;

            yield return new ArchivePlanetRow
            {
                PlanetName = S("pl_name"),
                HostName = S("hostname"),
                DiscoveryMethod = S("discoverymethod"),
                DiscoveryYear = I("disc_year"),
                DiscoveryFacility = S("disc_facility"),
                OrbitalPeriodDays = D("pl_orbper"),
                SemiMajorAxisAu = D("pl_orbsmax"),
                Eccentricity = D("pl_orbeccen"),
                RadiusEarth = D("pl_rade"),
                RadiusJupiter = D("pl_radj"),
                MassEarth = D("pl_bmasse"),
                MassJupiter = D("pl_bmassj"),
                EquilibriumTempK = D("pl_eqt"),
                InsolationEarth = D("pl_insol"),
                SpectralType = S("st_spectype"),
                StellarTeffK = D("st_teff"),
                StellarRadiusSun = D("st_rad"),
                StellarMassSun = D("st_mass"),
                StellarLogLuminosity = D("st_lum"),
                StellarMetallicity = D("st_met"),
                DistanceParsecs = D("sy_dist"),
                RightAscensionDeg = D("ra"),
                DeclinationDeg = D("dec"),
                StarsInSystem = I("sy_snum"),
                PlanetsInSystem = I("sy_pnum"),
                RowUpdatedAt = T("rowupdate"),
            };
        }
    }
}
