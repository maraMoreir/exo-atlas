using ExoAtlas.Domain.Media;
using ExoAtlas.Infrastructure.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Tests;

public class MediaEnricherTests : IDisposable
{
    private readonly TestDb _testDb = new();
    public void Dispose() => _testDb.Dispose();

    private sealed class FakeImageLibrary(Func<string, IReadOnlyList<NasaImage>> respond) : INasaImageLibrary
    {
        public Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken) =>
            Task.FromResult(respond(query));
    }

    private MediaEnricher CreateEnricher(Func<string, IReadOnlyList<NasaImage>> respond) =>
        new(_testDb.Create(), new FakeImageLibrary(respond), Options.Create(new NasaImageLibraryOptions()),
            TimeProvider.System, NullLogger<MediaEnricher>.Instance);

    private static IReadOnlyList<NasaImage> ImagesFor(string query, string idPrefix) =>
        [new NasaImage(idPrefix + query, query, null, "https://img/" + query, "JPL", null)];

    [Fact]
    public async Task A_failing_topic_does_not_abort_the_others_and_keeps_its_cache()
    {
        var firstRun = await CreateEnricher(query => ImagesFor(query, "id-")).RefreshAsync(default);
        Assert.Equal(MediaTopics.All.Count, firstRun.TopicsSucceeded);

        var secondRun = await CreateEnricher(query => query.Contains("TESS") ? throw new HttpRequestException("503") : ImagesFor(query, "new-"))
            .RefreshAsync(default);
        Assert.Equal(1, secondRun.TopicsFailed);
        Assert.Equal(MediaTopics.All.Count - 1, secondRun.TopicsSucceeded);

        await using var dbContext = _testDb.Create();
        var tessAsset = await dbContext.MediaAssets.SingleAsync(asset => asset.Topic == "tess");
        Assert.StartsWith("id-", tessAsset.NasaId);
        var keplerAsset = await dbContext.MediaAssets.SingleAsync(asset => asset.Topic == "kepler");
        Assert.StartsWith("new-", keplerAsset.NasaId);
    }

    [Fact]
    public async Task Empty_result_counts_as_failure_without_wiping_cache()
    {
        await CreateEnricher(query => ImagesFor(query, "id-")).RefreshAsync(default);
        var emptyRun = await CreateEnricher(_ => []).RefreshAsync(default);
        Assert.Equal(MediaTopics.All.Count, emptyRun.TopicsFailed);

        await using var dbContext = _testDb.Create();
        Assert.Equal(MediaTopics.All.Count, await dbContext.MediaAssets.CountAsync());
    }

    [Fact]
    public async Task Failed_save_rolls_back_and_keeps_previous_images()
    {
        await CreateEnricher(query => ImagesFor(query, "id-")).RefreshAsync(default);

        var brokenRun = await CreateEnricher(query => [new NasaImage("broken-" + query, null!, null, null, null, null)])
            .RefreshAsync(default);
        Assert.Equal(MediaTopics.All.Count, brokenRun.TopicsFailed);

        await using var dbContext = _testDb.Create();
        var assets = await dbContext.MediaAssets.ToListAsync();
        Assert.Equal(MediaTopics.All.Count, assets.Count);
        Assert.All(assets, asset => Assert.StartsWith("id-", asset.NasaId));
    }
}
