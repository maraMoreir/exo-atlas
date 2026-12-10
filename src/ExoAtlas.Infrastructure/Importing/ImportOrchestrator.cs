using ExoAtlas.Domain.Imports;
using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Media;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Importing;

public sealed class ImportOrchestrator(
    ExoAtlasDbContext dbContext,
    IExoplanetArchiveSource archiveSource,
    ExoplanetImporter importer,
    MediaEnricher mediaEnricher,
    IOptions<ImportOptions> options,
    TimeProvider timeProvider,
    ILogger<ImportOrchestrator> logger)
{
    public async Task<ImportRun> RunAsync(CancellationToken cancellationToken)
    {
        var sourceFile = options.Value.SourceFile;
        var importsFromFile = !string.IsNullOrWhiteSpace(sourceFile);
        var source = importsFromFile ? new CsvFileArchiveSource(sourceFile!) : archiveSource;
        var kind = importsFromFile ? ImportKind.File : ImportKind.Full;

        var runId = await StartRunAsync(kind, cancellationToken);
        using var logScope = logger.BeginScope(new Dictionary<string, object> { ["ImportRunId"] = runId, ["ImportKind"] = kind });
        logger.LogInformation("Import run started {ImportKind}", kind);

        ImportStats? importStats = null;
        MediaEnrichmentResult? mediaResult = null;
        string? error = null;
        try
        {
            importStats = await importer.ImportAsync(source.StreamAsync(cancellationToken), cancellationToken);
            if (options.Value.EnrichMedia)
                mediaResult = await mediaEnricher.RefreshAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            error = Truncate(exception.Message, MaxErrorLength);
            logger.LogError(exception, "Import run failed");
        }

        var finishedRun = await FinishRunAsync(runId, importStats, mediaResult, error);
        logger.LogInformation(
            "Import run finished {Status}: {RowsRead} rows, {Inserted} inserted, {Updated} updated, {Rejected} rejected, media {MediaOk}/{MediaFailed}",
            finishedRun.Status, finishedRun.RowsRead, finishedRun.PlanetsInserted, finishedRun.PlanetsUpdated,
            finishedRun.RowsRejected, finishedRun.MediaTopicsSucceeded, finishedRun.MediaTopicsFailed);
        return finishedRun;
    }

    private const int MaxErrorLength = 4000;

    private async Task<int> StartRunAsync(ImportKind kind, CancellationToken cancellationToken)
    {
        var importRun = new ImportRun { Kind = kind, Status = ImportStatus.Running, StartedAt = timeProvider.GetUtcNow() };
        dbContext.ImportRuns.Add(importRun);
        await dbContext.SaveChangesAsync(cancellationToken);
        dbContext.ChangeTracker.Clear();
        return importRun.Id;
    }

    private async Task<ImportRun> FinishRunAsync(int runId, ImportStats? importStats, MediaEnrichmentResult? mediaResult, string? error)
    {
        var importRun = await dbContext.ImportRuns.AsTracking().SingleAsync(run => run.Id == runId, CancellationToken.None);
        importRun.FinishedAt = timeProvider.GetUtcNow();
        importRun.RowsRead = importStats?.RowsRead ?? 0;
        importRun.RowsRejected = importStats?.RowsRejected ?? 0;
        importRun.PlanetsInserted = importStats?.Inserted ?? 0;
        importRun.PlanetsUpdated = importStats?.Updated ?? 0;
        importRun.SourceWatermark = importStats?.Watermark;
        importRun.MediaTopicsSucceeded = mediaResult?.TopicsSucceeded ?? 0;
        importRun.MediaTopicsFailed = mediaResult?.TopicsFailed ?? 0;
        importRun.Error = error;
        importRun.Status = error is not null ? ImportStatus.Failed
            : mediaResult is { TopicsFailed: > 0 } ? ImportStatus.PartiallySucceeded
            : ImportStatus.Succeeded;
        await dbContext.SaveChangesAsync(CancellationToken.None);
        return importRun;
    }

    private static string Truncate(string text, int maxLength) =>
        text.Length <= maxLength ? text : text[..maxLength];
}
