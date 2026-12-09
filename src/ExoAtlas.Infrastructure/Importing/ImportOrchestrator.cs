using ExoAtlas.Domain.Imports;
using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Media;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Importing;

/// <summary>Runs one import: chooses full vs incremental, imports planets, enriches media and records an <see cref="ImportRun"/>.</summary>
public sealed class ImportOrchestrator(
    ExoAtlasDbContext db,
    IExoplanetArchiveSource archive,
    ExoplanetImporter importer,
    MediaEnricher media,
    IOptions<ImportOptions> options,
    TimeProvider clock,
    ILogger<ImportOrchestrator> logger)
{
    public async Task<ImportRun> RunAsync(CancellationToken ct)
    {
        var fromFile = !string.IsNullOrWhiteSpace(options.Value.SourceFile);
        var source = fromFile ? new CsvFileArchiveSource(options.Value.SourceFile!) : archive;

        var lastGood = (await db.ImportRuns.AsNoTracking()
                .Where(r => r.Status == ImportStatus.Succeeded || r.Status == ImportStatus.PartiallySucceeded)
                .OrderByDescending(r => r.Id).Take(20).ToListAsync(ct))
            .FirstOrDefault(r => r.SourceWatermark is not null);
        var watermark = fromFile ? null : lastGood?.SourceWatermark;
        var kind = fromFile ? ImportKind.File : watermark is null ? ImportKind.Full : ImportKind.Incremental;

        var run = new ImportRun { Kind = kind, Status = ImportStatus.Running, StartedAt = clock.GetUtcNow() };
        db.ImportRuns.Add(run);
        await db.SaveChangesAsync(ct);
        var runId = run.Id;
        db.ChangeTracker.Clear();

        using var scope = logger.BeginScope(new Dictionary<string, object> { ["ImportRunId"] = runId, ["ImportKind"] = kind });
        logger.LogInformation("Import run started {ImportKind} since {Watermark}", kind, watermark);

        ImportStats? stats = null;
        MediaEnrichmentResult? mediaResult = null;
        string? error = null;
        try
        {
            stats = await importer.ImportAsync(source.StreamAsync(watermark, ct), ct);
            if (options.Value.EnrichMedia)
                mediaResult = await media.RefreshAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            error = ex.Message;
            logger.LogError(ex, "Import run failed");
        }

        var final = await db.ImportRuns.SingleAsync(r => r.Id == runId, CancellationToken.None);
        final.FinishedAt = clock.GetUtcNow();
        final.RowsRead = stats?.RowsRead ?? 0;
        final.RowsRejected = stats?.RowsRejected ?? 0;
        final.PlanetsInserted = stats?.Inserted ?? 0;
        final.PlanetsUpdated = stats?.Updated ?? 0;
        final.SourceWatermark = Max(watermark, stats?.Watermark);
        final.MediaTopicsSucceeded = mediaResult?.TopicsSucceeded ?? 0;
        final.MediaTopicsFailed = mediaResult?.TopicsFailed ?? 0;
        final.Error = error;
        final.Status = error is not null ? ImportStatus.Failed
            : mediaResult is { TopicsFailed: > 0 } ? ImportStatus.PartiallySucceeded
            : ImportStatus.Succeeded;
        await db.SaveChangesAsync(CancellationToken.None);

        logger.LogInformation("Import run finished {Status}: {RowsRead} rows, {Inserted} inserted, {Updated} updated, {Rejected} rejected, media {MediaOk}/{MediaFailed}",
            final.Status, final.RowsRead, final.PlanetsInserted, final.PlanetsUpdated, final.RowsRejected, final.MediaTopicsSucceeded, final.MediaTopicsFailed);
        return final;
    }

    private static DateTimeOffset? Max(DateTimeOffset? a, DateTimeOffset? b) => (a, b) switch
    {
        (null, _) => b,
        (_, null) => a,
        _ => a > b ? a : b,
    };
}
