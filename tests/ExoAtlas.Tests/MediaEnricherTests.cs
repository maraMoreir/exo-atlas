using ExoAtlas.Domain.Media;
using ExoAtlas.Infrastructure.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Tests;

public class MediaEnricherTests : IDisposable
{
    private readonly TestDb _db = new();
    public void Dispose() => _db.Dispose();

    private sealed class FakeLibrary(Func<string, IReadOnlyList<NasaImage>> respond) : INasaImageLibrary
    {
        public Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int max, CancellationToken ct) => Task.FromResult(respond(query));
    }

    private MediaEnricher Create(Func<string, IReadOnlyList<NasaImage>> respond)
        => new(_db.Create(), new FakeLibrary(respond), Options.Create(new NasaImageLibraryOptions()), TimeProvider.System, NullLogger<MediaEnricher>.Instance);

    [Fact]
    public async Task A_failing_topic_does_not_abort_the_others_and_keeps_its_cache()
    {
        // First run: everything succeeds.
        var first = await Create(q => [new NasaImage("id-" + q, q, null, "https://img/" + q, "JPL", null)]).RefreshAsync(default);
        Assert.Equal(MediaTopics.All.Count, first.TopicsSucceeded);

        // Second run: TESS topic fails.
        var second = await Create(q => q.Contains("TESS") ? throw new HttpRequestException("503") : [new NasaImage("new-" + q, q, null, null, null, null)])
            .RefreshAsync(default);
        Assert.Equal(1, second.TopicsFailed);
        Assert.Equal(MediaTopics.All.Count - 1, second.TopicsSucceeded);

        await using var db = _db.Create();
        var tess = await db.MediaAssets.SingleAsync(m => m.Topic == "tess");
        Assert.StartsWith("id-", tess.NasaId); // previous asset kept
        var kepler = await db.MediaAssets.SingleAsync(m => m.Topic == "kepler");
        Assert.StartsWith("new-", kepler.NasaId); // refreshed
    }

    [Fact]
    public async Task Empty_result_counts_as_failure_without_wiping_cache()
    {
        await Create(q => [new NasaImage("id-" + q, q, null, null, null, null)]).RefreshAsync(default);
        var r = await Create(_ => []).RefreshAsync(default);
        Assert.Equal(MediaTopics.All.Count, r.TopicsFailed);
        await using var db = _db.Create();
        Assert.Equal(MediaTopics.All.Count, await db.MediaAssets.CountAsync());
    }
}
