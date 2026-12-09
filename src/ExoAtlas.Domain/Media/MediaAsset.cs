namespace ExoAtlas.Domain.Media;

/// <summary>Image metadata cached from the NASA Image and Video Library, grouped by topic.</summary>
public class MediaAsset
{
    public int Id { get; set; }
    public required string NasaId { get; set; }
    public required string Topic { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? PreviewUrl { get; set; }
    public required string DetailsUrl { get; set; }
    public string? Center { get; set; }
    public DateTimeOffset? DateCreated { get; set; }
    public int Rank { get; set; }
    public DateTimeOffset RefreshedAt { get; set; }
}
