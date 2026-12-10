namespace ExoAtlas.Domain.Media;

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
