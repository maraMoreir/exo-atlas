namespace ExoAtlas.Infrastructure.Importing;

public sealed class ImportOptions
{
    public const string Section = "Import";
    public int BatchSize { get; set; } = 500;
    public bool RunOnStartup { get; set; } = true;
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(24);
    public string? SourceFile { get; set; }
    public bool EnrichMedia { get; set; } = true;
}

public sealed record ImportStats(int RowsRead, int RowsRejected, int Inserted, int Updated, DateTimeOffset? Watermark);
