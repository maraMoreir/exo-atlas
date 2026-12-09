namespace ExoAtlas.Infrastructure.Archive;

public sealed class ExoplanetArchiveOptions
{
    public const string Section = "ExoplanetArchive";
    public Uri BaseUrl { get; set; } = new("https://exoplanetarchive.ipac.caltech.edu/");
    /// <summary>Planetary Systems Composite Parameters: one row per planet with the best available values.</summary>
    public string Table { get; set; } = "pscomppars";
    /// <summary>Timeout for a single TAP download (the full table takes a while to stream).</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(10);
}
