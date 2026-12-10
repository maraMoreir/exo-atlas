using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace ExoAtlas.Infrastructure.Archive;

public static class ArchiveCsvReader
{
    private const int BufferSize = 64 * 1024;

    public static async IAsyncEnumerable<ArchivePlanetRow> ReadAsync(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: BufferSize);
        var csv = new CsvRecordReader(reader);

        var header = await csv.ReadRecordAsync(cancellationToken);
        if (header is null) yield break;

        var columnIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var columnIndex = 0; columnIndex < header.Count; columnIndex++)
            columnIndexes.TryAdd(header[columnIndex].Trim(), columnIndex);

        while (await csv.ReadRecordAsync(cancellationToken) is { } fields)
        {
            var record = new ArchiveRecord(columnIndexes, fields);
            yield return new ArchivePlanetRow
            {
                PlanetName = record.Text("pl_name"),
                HostName = record.Text("hostname"),
                DiscoveryMethod = record.Text("discoverymethod"),
                DiscoveryYear = record.Integer("disc_year"),
                DiscoveryFacility = record.Text("disc_facility"),
                OrbitalPeriodDays = record.Number("pl_orbper"),
                SemiMajorAxisAu = record.Number("pl_orbsmax"),
                Eccentricity = record.Number("pl_orbeccen"),
                RadiusEarth = record.Number("pl_rade"),
                RadiusJupiter = record.Number("pl_radj"),
                MassEarth = record.Number("pl_bmasse"),
                MassJupiter = record.Number("pl_bmassj"),
                EquilibriumTempK = record.Number("pl_eqt"),
                InsolationEarth = record.Number("pl_insol"),
                SpectralType = record.Text("st_spectype"),
                StellarTeffK = record.Number("st_teff"),
                StellarRadiusSun = record.Number("st_rad"),
                StellarMassSun = record.Number("st_mass"),
                StellarLogLuminosity = record.Number("st_lum"),
                StellarMetallicity = record.Number("st_met"),
                DistanceParsecs = record.Number("sy_dist"),
                RightAscensionDeg = record.Number("ra"),
                DeclinationDeg = record.Number("dec"),
                StarsInSystem = record.Integer("sy_snum"),
                PlanetsInSystem = record.Integer("sy_pnum"),
                RowUpdatedAt = record.Timestamp("rowupdate"),
            };
        }
    }

    private readonly record struct ArchiveRecord(Dictionary<string, int> ColumnIndexes, List<string> Fields)
    {
        public string? Text(string column) =>
            ColumnIndexes.TryGetValue(column, out var columnIndex)
            && columnIndex < Fields.Count
            && !string.IsNullOrWhiteSpace(Fields[columnIndex])
                ? Fields[columnIndex].Trim()
                : null;

        public double? Number(string column) =>
            double.TryParse(Text(column), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)
                ? number
                : null;

        public int? Integer(string column) =>
            int.TryParse(Text(column), NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer) ? integer : null;

        public DateTimeOffset? Timestamp(string column) =>
            DateTimeOffset.TryParse(Text(column), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var timestamp)
                ? timestamp
                : null;
    }
}
