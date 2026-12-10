using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Archive;

public interface IExoplanetArchiveSource
{
    IAsyncEnumerable<ArchivePlanetRow> StreamAsync(CancellationToken cancellationToken);
}

/// <summary>
/// NASA Exoplanet Archive TAP client. The composite table has no row-update column, so every request
/// downloads the full table; the CSV response is streamed and never buffered whole.
/// </summary>
public sealed class NasaExoplanetArchiveClient(
    HttpClient httpClient,
    IOptions<ExoplanetArchiveOptions> options,
    ILogger<NasaExoplanetArchiveClient> logger) : IExoplanetArchiveSource
{
    public async IAsyncEnumerable<ArchivePlanetRow> StreamAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var table = options.Value.Table;
        var requestUri = $"TAP/sync?query={Uri.EscapeDataString(BuildQuery(table))}&format=csv";
        logger.LogInformation("Requesting exoplanet archive table {Table}", table);

        using var response = await httpClient.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await foreach (var row in ArchiveCsvReader.ReadAsync(stream, cancellationToken))
            yield return row;
    }

    public static string BuildQuery(string table) =>
        $"select {string.Join(',', ArchivePlanetRow.TapColumns)} from {table} order by pl_name";
}

public sealed class CsvFileArchiveSource(string filePath) : IExoplanetArchiveSource
{
    private const int BufferSize = 64 * 1024;

    public async IAsyncEnumerable<ArchivePlanetRow> StreamAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);
        await foreach (var row in ArchiveCsvReader.ReadAsync(file, cancellationToken))
            yield return row;
    }
}
