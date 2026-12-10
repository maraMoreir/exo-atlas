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
    private const string DefaultSqliteConnectionString = "Data Source=data/exoatlas.db";
    private const int MaxCachePayloadBytes = 4 * 1024 * 1024;

    public static IServiceCollection AddExoAtlasPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var databaseSection = configuration.GetSection(DatabaseOptions.Section);
        services.Configure<DatabaseOptions>(databaseSection);

        var provider = databaseSection.Get<DatabaseOptions>()?.Provider ?? DatabaseProvider.Sqlite;
        var connectionString = configuration.GetConnectionString(ConnectionStringName) ?? DefaultSqliteConnectionString;
        if (provider == DatabaseProvider.Sqlite)
            connectionString = SqlitePaths.Resolve(connectionString);

        services.AddDbContext<ExoAtlasDbContext>(dbOptions => ConfigureProvider(dbOptions, provider, connectionString));
        services.AddSingleton(TimeProvider.System);
        return services;
    }

    public static DbContextOptionsBuilder ConfigureProvider(DbContextOptionsBuilder dbOptions, DatabaseProvider provider, string connectionString) =>
        provider == DatabaseProvider.Postgres
            ? dbOptions.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(DatabaseOptions.PostgresMigrationsAssembly))
            : dbOptions.UseSqlite(connectionString, sqlite => sqlite.MigrationsAssembly(DatabaseOptions.SqliteMigrationsAssembly));

    public static IServiceCollection AddExoAtlasReadSide(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ReadCacheOptions>(configuration.GetSection(ReadCacheOptions.Section));
        services.AddMemoryCache();
        services.AddHybridCache(cacheOptions =>
        {
            cacheOptions.MaximumPayloadBytes = MaxCachePayloadBytes;
            cacheOptions.DefaultEntryOptions = new()
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(5),
            };
        });
        services.AddSingleton<DataVersionProvider>();
        services.AddSingleton<ExoplanetReadCache>();
        services.AddScoped<ExoplanetQueryService>();
        return services;
    }

    public static IServiceCollection AddExoAtlasImport(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ImportOptions>(configuration.GetSection(ImportOptions.Section));
        services.Configure<ExoplanetArchiveOptions>(configuration.GetSection(ExoplanetArchiveOptions.Section));
        services.Configure<NasaImageLibraryOptions>(configuration.GetSection(NasaImageLibraryOptions.Section));

        services.AddHttpClient<IExoplanetArchiveSource, NasaExoplanetArchiveClient>((serviceProvider, httpClient) =>
            {
                var archiveOptions = serviceProvider.GetRequiredService<IOptions<ExoplanetArchiveOptions>>().Value;
                httpClient.BaseAddress = archiveOptions.BaseUrl;
                httpClient.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddResilienceHandler("exoplanet-archive", (pipeline, context) =>
            {
                var archiveOptions = context.ServiceProvider.GetRequiredService<IOptions<ExoplanetArchiveOptions>>().Value;
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    Delay = TimeSpan.FromSeconds(5),
                });
                pipeline.AddTimeout(archiveOptions.RequestTimeout);
            });

        services.AddHttpClient<INasaImageLibrary, NasaImageLibraryClient>((serviceProvider, httpClient) =>
            {
                httpClient.BaseAddress = serviceProvider.GetRequiredService<IOptions<NasaImageLibraryOptions>>().Value.BaseUrl;
            })
            .AddStandardResilienceHandler();

        services.AddScoped<ExoplanetImporter>();
        services.AddScoped<MediaEnricher>();
        services.AddScoped<ImportOrchestrator>();
        return services;
    }
}
