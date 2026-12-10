using ExoAtlas.Infrastructure.Archive;
using ExoAtlas.Infrastructure.Media;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExoAtlas.Tests;

/// <summary>Runs only when EXOATLAS_LIVE_TESTS=1, because it calls the real NASA services over the network.</summary>
public sealed class LiveFactAttribute : FactAttribute
{
    public const string EnvironmentVariable = "EXOATLAS_LIVE_TESTS";

    public LiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable(EnvironmentVariable) != "1")
            Skip = $"Defina {EnvironmentVariable}=1 para rodar os testes contra as APIs reais da NASA.";
    }
}

[Trait("Category", "Live")]
public class LiveNasaTests
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromMinutes(5);

    [LiveFact]
    public async Task Exoplanet_archive_streams_normalizable_rows()
    {
        var archiveOptions = new ExoplanetArchiveOptions();
        using var httpClient = new HttpClient { BaseAddress = archiveOptions.BaseUrl, Timeout = RequestTimeout };
        var archiveClient = new NasaExoplanetArchiveClient(httpClient, Options.Create(archiveOptions), NullLogger<NasaExoplanetArchiveClient>.Instance);
        using var cancellation = new CancellationTokenSource(RequestTimeout);

        var rows = new List<ArchivePlanetRow>();
        await foreach (var row in archiveClient.StreamAsync(cancellation.Token))
        {
            rows.Add(row);
            if (rows.Count == 200) break;
        }

        Assert.Equal(200, rows.Count);
        Assert.All(rows, row => Assert.NotNull(PlanetNormalizer.Normalize(row)));
        Assert.Contains(rows, row => row.RadiusEarth is not null && row.OrbitalPeriodDays is not null);
    }

    [LiveFact]
    public async Task Image_library_returns_images_with_previews()
    {
        var libraryOptions = new NasaImageLibraryOptions();
        using var httpClient = new HttpClient { BaseAddress = libraryOptions.BaseUrl, Timeout = RequestTimeout };
        var imageLibrary = new NasaImageLibraryClient(httpClient);

        var images = await imageLibrary.SearchAsync("Kepler space telescope", libraryOptions.MaxAssetsPerTopic, CancellationToken.None);

        Assert.NotEmpty(images);
        Assert.All(images, image => Assert.StartsWith("https://images.nasa.gov/details/", image.DetailsUrl));
        Assert.Contains(images, image => image.PreviewUrl is not null);
    }
}
