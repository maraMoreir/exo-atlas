using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Caching;

public enum ReadCacheKind { List, Detail, Compare }

public sealed class ReadCacheOptions
{
    public const string Section = "ReadCache";
    public TimeSpan ListTtl { get; set; } = TimeSpan.FromMinutes(5);
    public TimeSpan DetailTtl { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan CompareTtl { get; set; } = TimeSpan.FromMinutes(30);
}

public sealed class ExoplanetReadCache(
    HybridCache hybridCache,
    DataVersionProvider dataVersionProvider,
    IOptions<ReadCacheOptions> options,
    ILogger<ExoplanetReadCache> logger)
{
    public async Task<TValue> GetOrCreateAsync<TValue>(
        ReadCacheKind kind,
        string key,
        Func<CancellationToken, ValueTask<TValue>> factory,
        CancellationToken cancellationToken)
    {
        var dataVersion = await dataVersionProvider.GetAsync(cancellationToken);
        var cacheKey = $"exo:{kind.ToString().ToLowerInvariant()}:v{dataVersion}:{key}";
        var timeToLive = TimeToLive(kind);
        var entryOptions = new HybridCacheEntryOptions { Expiration = timeToLive, LocalCacheExpiration = timeToLive };

        var wasMiss = false;
        var value = await hybridCache.GetOrCreateAsync(
            cacheKey,
            async factoryCancellation =>
            {
                wasMiss = true;
                return await factory(factoryCancellation);
            },
            entryOptions,
            cancellationToken: cancellationToken);

        logger.LogDebug("Read cache {CacheKind} {CacheResult} {CacheKey}", kind, wasMiss ? "miss" : "hit", cacheKey);
        return value;
    }

    private TimeSpan TimeToLive(ReadCacheKind kind) => kind switch
    {
        ReadCacheKind.List => options.Value.ListTtl,
        ReadCacheKind.Compare => options.Value.CompareTtl,
        _ => options.Value.DetailTtl,
    };
}
