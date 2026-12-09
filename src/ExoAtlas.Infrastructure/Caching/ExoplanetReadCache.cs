using ExoAtlas.Infrastructure.Queries;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Infrastructure.Caching;

public sealed class ReadCacheOptions
{
    public const string Section = "ReadCache";
    public TimeSpan ListTtl { get; set; } = TimeSpan.FromMinutes(5);
    public TimeSpan DetailTtl { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan CompareTtl { get; set; } = TimeSpan.FromMinutes(30);
}

/// <summary>
/// HybridCache wrapper (in-memory L1; plug Redis as L2 via IDistributedCache with no code change).
/// HybridCache also coalesces concurrent misses for the same key (stampede protection).
/// </summary>
public sealed class ExoplanetReadCache(HybridCache cache, DataVersionProvider version, IOptions<ReadCacheOptions> options, ILogger<ExoplanetReadCache> logger)
{
    public async Task<T> GetOrCreateAsync<T>(string kind, string key, Func<CancellationToken, ValueTask<T>> factory, CancellationToken ct)
    {
        var v = await version.GetAsync(ct);
        var fullKey = $"exo:{kind}:v{v}:{key}";
        var ttl = kind switch
        {
            "list" => options.Value.ListTtl,
            "compare" => options.Value.CompareTtl,
            _ => options.Value.DetailTtl,
        };
        var miss = false;
        var result = await cache.GetOrCreateAsync(fullKey, async token => { miss = true; return await factory(token); },
            new HybridCacheEntryOptions { Expiration = ttl, LocalCacheExpiration = ttl }, cancellationToken: ct);
        logger.LogDebug("Read cache {CacheKind} {CacheResult} {CacheKey}", kind, miss ? "miss" : "hit", fullKey);
        return result;
    }
}
