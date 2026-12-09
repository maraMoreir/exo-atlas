using ExoAtlas.Domain.Media;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Media;

public sealed record MediaEnrichmentResult(int TopicsSucceeded, int TopicsFailed, int AssetsStored);

/// <summary>
/// Refreshes the cached NASA images for every media topic. A failing topic does not abort the run:
/// it is logged (structured) and its previously cached assets are kept.
/// </summary>
public sealed class MediaEnricher(
    ExoAtlasDbContext db,
    INasaImageLibrary library,
    IOptions<NasaImageLibraryOptions> options,
    TimeProvider clock,
    ILogger<MediaEnricher> logger)
{
    public async Task<MediaEnrichmentResult> RefreshAsync(CancellationToken ct)
    {
        int ok = 0, failed = 0, stored = 0;
        foreach (var topic in MediaTopics.All)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var images = await library.SearchAsync(topic.SearchQuery, options.Value.MaxAssetsPerTopic, ct);
                if (images.Count == 0)
                {
                    logger.LogWarning("Media enrichment returned no images for {Topic} ({Query}); keeping cached assets", topic.Key, topic.SearchQuery);
                    failed++;
                    continue;
                }

                await db.MediaAssets.Where(m => m.Topic == topic.Key).ExecuteDeleteAsync(ct);
                var now = clock.GetUtcNow();
                db.MediaAssets.AddRange(images.DistinctBy(i => i.NasaId).Select((img, rank) => new MediaAsset
                {
                    NasaId = img.NasaId,
                    Topic = topic.Key,
                    Title = img.Title,
                    Description = img.Description,
                    PreviewUrl = img.PreviewUrl,
                    DetailsUrl = img.DetailsUrl,
                    Center = img.Center,
                    DateCreated = img.DateCreated,
                    Rank = rank,
                    RefreshedAt = now,
                }));
                stored += await db.SaveChangesAsync(ct);
                db.ChangeTracker.Clear();
                ok++;
                logger.LogInformation("Media enrichment stored {Count} images for {Topic}", images.Count, topic.Key);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                failed++;
                db.ChangeTracker.Clear();
                logger.LogWarning(ex, "Media enrichment failed for {Topic} ({Query}); keeping cached assets", topic.Key, topic.SearchQuery);
            }
        }

        if (failed > 0)
            logger.LogWarning("Media enrichment partially failed: {Succeeded} topics ok, {Failed} topics failed", ok, failed);
        return new MediaEnrichmentResult(ok, failed, stored);
    }
}
