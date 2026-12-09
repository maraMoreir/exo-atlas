using ExoAtlas.Domain.Imports;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace ExoAtlas.Infrastructure.Caching;

/// <summary>
/// Version of the read data = id of the last finished import run (including failed ones, whose committed batches are visible).
/// It is part of every cache key, so when the worker (a separate process) finishes an import the API stops serving
/// stale entries. The version itself is memoized briefly to keep the lookup off the hot path.
/// </summary>
public sealed class DataVersionProvider(IServiceScopeFactory scopes, IMemoryCache memory)
{
    public static readonly TimeSpan Memo = TimeSpan.FromSeconds(30);
    private const string Key = "exo:data-version";

    public async Task<int> GetAsync(CancellationToken ct) =>
        await memory.GetOrCreateAsync(Key, async e =>
        {
            e.AbsoluteExpirationRelativeToNow = Memo;
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ExoAtlasDbContext>();
            return await db.ImportRuns.Where(r => r.Status != ImportStatus.Running).MaxAsync(r => (int?)r.Id, ct) ?? 0;
        });

    public void Invalidate() => memory.Remove(Key);
}
