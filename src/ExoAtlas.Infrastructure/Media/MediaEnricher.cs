using ExoAtlas.Domain.Media;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Media;

public sealed record MediaEnrichmentResult(int TopicsSucceeded, int TopicsFailed, int AssetsStored);

/// <summary>
/// Refreshes the cached NASA images of every media topic. Each topic is replaced inside a transaction,
/// so a failing topic keeps its previous images and does not abort the others.
/// </summary>
public sealed class MediaEnricher(
    ExoAtlasDbContext dbContext,
    INasaImageLibrary imageLibrary,
    IOptions<NasaImageLibraryOptions> options,
    TimeProvider timeProvider,
    ILogger<MediaEnricher> logger)
{
    public async Task<MediaEnrichmentResult> RefreshAsync(CancellationToken cancellationToken)
    {
        int topicsSucceeded = 0, topicsFailed = 0, assetsStored = 0;
        foreach (var topic in MediaTopics.All)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var images = await imageLibrary.SearchAsync(topic.SearchQuery, options.Value.MaxAssetsPerTopic, cancellationToken);
                if (images.Count == 0)
                {
                    topicsFailed++;
                    logger.LogWarning("Media enrichment returned no images for {Topic} ({Query}); keeping cached assets", topic.Key, topic.SearchQuery);
                    continue;
                }

                assetsStored += await ReplaceTopicAssetsAsync(topic, images, cancellationToken);
                topicsSucceeded++;
                logger.LogInformation("Media enrichment stored {Count} images for {Topic}", images.Count, topic.Key);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                topicsFailed++;
                dbContext.ChangeTracker.Clear();
                logger.LogWarning(exception, "Media enrichment failed for {Topic} ({Query}); keeping cached assets", topic.Key, topic.SearchQuery);
            }
        }

        if (topicsFailed > 0)
            logger.LogWarning("Media enrichment partially failed: {Succeeded} topics ok, {Failed} topics failed", topicsSucceeded, topicsFailed);
        return new MediaEnrichmentResult(topicsSucceeded, topicsFailed, assetsStored);
    }

    private async Task<int> ReplaceTopicAssetsAsync(MediaTopic topic, IReadOnlyList<NasaImage> images, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.MediaAssets.Where(asset => asset.Topic == topic.Key).ExecuteDeleteAsync(cancellationToken);

        var refreshedAt = timeProvider.GetUtcNow();
        var assets = images
            .DistinctBy(image => image.NasaId)
            .Select((image, rank) => new MediaAsset
            {
                NasaId = image.NasaId,
                Topic = topic.Key,
                Title = image.Title,
                Description = image.Description,
                PreviewUrl = image.PreviewUrl,
                DetailsUrl = image.DetailsUrl,
                Center = image.Center,
                DateCreated = image.DateCreated,
                Rank = rank,
                RefreshedAt = refreshedAt,
            });
        dbContext.MediaAssets.AddRange(assets);

        var stored = await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        dbContext.ChangeTracker.Clear();
        return stored;
    }
}
