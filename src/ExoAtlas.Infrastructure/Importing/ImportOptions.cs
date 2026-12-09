namespace ExoAtlas.Infrastructure.Importing;

public sealed class ImportOptions
{
    public const string Section = "Import";
    /// <summary>Rows per database batch; the change tracker is cleared after each batch to bound memory.</summary>
    public int BatchSize { get; set; } = 500;
    public bool RunOnStartup { get; set; } = true;
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(24);
    /// <summary>Optional local CSV (archive columns) to import instead of calling the TAP service.</summary>
    public string? SourceFile { get; set; }
    public bool EnrichMedia { get; set; } = true;
}

public sealed record ImportStats(int RowsRead, int RowsRejected, int Inserted, int Updated, DateTimeOffset? Watermark);
