namespace ExoAtlas.Infrastructure.Archive;

public sealed class ExoplanetArchiveOptions
{
    public const string Section = "ExoplanetArchive";
    public Uri BaseUrl { get; set; } = new("https://exoplanetarchive.ipac.caltech.edu/");
    public string Table { get; set; } = "pscomppars";
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(10);
}
