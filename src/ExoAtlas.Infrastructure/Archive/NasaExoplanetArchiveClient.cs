using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Archive;

public interface IExoplanetArchiveSource
{
    /// <summary>Streams rows updated after <paramref name="updatedSince"/> (all rows when null).</summary>
    IAsyncEnumerable<ArchivePlanetRow> StreamAsync(DateTimeOffset? updatedSince, CancellationToken ct);
}

/// <summary>NASA Exoplanet Archive TAP (sync) client. The CSV response is streamed, never buffered whole.</summary>
public sealed class NasaExoplanetArchiveClient(HttpClient http, IOptions<ExoplanetArchiveOptions> options, ILogger<NasaExoplanetArchiveClient> logger)
    : IExoplanetArchiveSource
{
    public async IAsyncEnumerable<ArchivePlanetRow> StreamAsync(DateTimeOffset? updatedSince, [EnumeratorCancellation] CancellationToken ct)
    {
        var adql = BuildQuery(options.Value.Table, updatedSince);
        var url = $"TAP/sync?query={Uri.EscapeDataString(adql)}&format=csv";
        logger.LogInformation("Requesting exoplanet archive {Table} {UpdatedSince}", options.Value.Table, updatedSince);

        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        await foreach (var row in ArchiveCsvReader.ReadAsync(stream, ct))
            yield return row;
    }

    public static string BuildQuery(string table, DateTimeOffset? updatedSince)
    {
        var sql = $"select {string.Join(',', ArchivePlanetRow.Columns)} from {table}";
        if (updatedSince is { } since)
            sql += $" where rowupdate > to_date('{since.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}','yyyy-mm-dd')";
        return sql + " order by pl_name";
    }
}

/// <summary>Batch import from a CSV previously downloaded from the archive (same columns).</summary>
public sealed class CsvFileArchiveSource(string path) : IExoplanetArchiveSource
{
    public async IAsyncEnumerable<ArchivePlanetRow> StreamAsync(DateTimeOffset? updatedSince, [EnumeratorCancellation] CancellationToken ct)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, useAsync: true);
        await foreach (var row in ArchiveCsvReader.ReadAsync(file, ct))
        {
            if (updatedSince is null || row.RowUpdatedAt is null || row.RowUpdatedAt > updatedSince)
                yield return row;
        }
    }
}
