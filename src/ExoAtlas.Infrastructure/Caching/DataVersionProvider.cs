using ExoAtlas.Domain.Imports;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace ExoAtlas.Infrastructure.Caching;

/// <summary>
/// Version of the read data: the id of the last finished import run. It is part of every cache key, so when
/// the worker (a separate process) finishes an import the API stops serving stale entries.
/// </summary>
public sealed class DataVersionProvider(IServiceScopeFactory scopeFactory, IMemoryCache memoryCache)
{
    public static readonly TimeSpan MemoizationWindow = TimeSpan.FromSeconds(30);
    private const string CacheKey = "exo:data-version";

    public async Task<int> GetAsync(CancellationToken cancellationToken) =>
        await memoryCache.GetOrCreateAsync(CacheKey, async cacheEntry =>
        {
            cacheEntry.AbsoluteExpirationRelativeToNow = MemoizationWindow;
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ExoAtlasDbContext>();
            return await dbContext.ImportRuns
                .Where(importRun => importRun.Status != ImportStatus.Running)
                .MaxAsync(importRun => (int?)importRun.Id, cancellationToken) ?? 0;
        });

    public void Invalidate() => memoryCache.Remove(CacheKey);
}
