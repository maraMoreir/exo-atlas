using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Caching;
using ExoAtlas.Infrastructure.Importing;
using ExoAtlas.Infrastructure.Media;
using ExoAtlas.Infrastructure.Persistence;
using ExoAtlas.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;

namespace ExoAtlas.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "ExoAtlas";

    public static IServiceCollection AddExoAtlasPersistence(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<DatabaseOptions>(config.GetSection(DatabaseOptions.Section));
        var provider = config.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>()?.Provider ?? DatabaseProvider.Sqlite;
        var cs = config.GetConnectionString(ConnectionStringName) ?? "Data Source=data/exoatlas.db";
        if (provider == DatabaseProvider.Sqlite) cs = SqlitePaths.Resolve(cs);

        services.AddDbContext<ExoAtlasDbContext>(o =>
        {
            _ = provider switch
            {
                DatabaseProvider.Postgres => o.UseNpgsql(cs),
                _ => o.UseSqlite(cs),
            };
        });
        services.AddSingleton(TimeProvider.System);
        return services;
    }

    /// <summary>Read side used by the API: query services + HybridCache.</summary>
    public static IServiceCollection AddExoAtlasReadSide(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<ReadCacheOptions>(config.GetSection(ReadCacheOptions.Section));
        services.AddMemoryCache();
        services.AddHybridCache(o =>
        {
            o.MaximumPayloadBytes = 4 * 1024 * 1024;
            o.DefaultEntryOptions = new() { Expiration = TimeSpan.FromMinutes(5), LocalCacheExpiration = TimeSpan.FromMinutes(5) };
        });
        services.AddSingleton<DataVersionProvider>();
        services.AddSingleton<ExoplanetReadCache>();
        services.AddScoped<ExoplanetQueryService>();
        return services;
    }

    /// <summary>Write side used by the worker: archive + image clients (with retry/timeout/circuit breaker), importer, enricher.</summary>
    public static IServiceCollection AddExoAtlasImport(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<ImportOptions>(config.GetSection(ImportOptions.Section));
        services.Configure<ExoplanetArchiveOptions>(config.GetSection(ExoplanetArchiveOptions.Section));
        services.Configure<NasaImageLibraryOptions>(config.GetSection(NasaImageLibraryOptions.Section));

        services.AddHttpClient<IExoplanetArchiveSource, NasaExoplanetArchiveClient>((sp, c) =>
            {
                var o = sp.GetRequiredService<IOptions<ExoplanetArchiveOptions>>().Value;
                c.BaseAddress = o.BaseUrl;
                c.Timeout = Timeout.InfiniteTimeSpan; // governed by the resilience pipeline below
            })
            .AddResilienceHandler("exoplanet-archive", (b, ctx) =>
            {
                var o = ctx.ServiceProvider.GetRequiredService<IOptions<ExoplanetArchiveOptions>>().Value;
                b.AddRetry(new HttpRetryStrategyOptions { MaxRetryAttempts = 3, BackoffType = DelayBackoffType.Exponential, UseJitter = true, Delay = TimeSpan.FromSeconds(5) });
                b.AddTimeout(o.RequestTimeout); // until headers arrive; the body is then streamed
            });

        services.AddHttpClient<INasaImageLibrary, NasaImageLibraryClient>((sp, c) =>
            {
                c.BaseAddress = sp.GetRequiredService<IOptions<NasaImageLibraryOptions>>().Value.BaseUrl;
            })
            .AddStandardResilienceHandler(); // retry + attempt timeout + circuit breaker

        services.AddScoped<ExoplanetImporter>();
        services.AddScoped<MediaEnricher>();
        services.AddScoped<ImportOrchestrator>();
        return services;
    }
}
