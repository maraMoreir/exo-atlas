namespace ExoAtlas.Domain.Imports;

public enum ImportKind { Full, File }

public enum ImportStatus { Running, Succeeded, PartiallySucceeded, Failed }

public class ImportRun
{
    public int Id { get; set; }
    public ImportKind Kind { get; set; }
    public ImportStatus Status { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public int RowsRead { get; set; }
    public int RowsRejected { get; set; }
    public int PlanetsInserted { get; set; }
    public int PlanetsUpdated { get; set; }
    public int MediaTopicsSucceeded { get; set; }
    public int MediaTopicsFailed { get; set; }
    public DateTimeOffset? SourceWatermark { get; set; }
    public string? Error { get; set; }
}
