using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ExoAtlas.Infrastructure.Media;

public sealed class NasaImageLibraryOptions
{
    public const string Section = "NasaImageLibrary";
    public Uri BaseUrl { get; set; } = new("https://images-api.nasa.gov/");
    public int MaxAssetsPerTopic { get; set; } = 8;
}

public sealed record NasaImage(string NasaId, string Title, string? Description, string? PreviewUrl, string? Center, DateTimeOffset? DateCreated)
{
    public string DetailsUrl => $"https://images.nasa.gov/details/{Uri.EscapeDataString(NasaId)}";
}

public interface INasaImageLibrary
{
    Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken);
}

/// <summary>Client for https://images-api.nasa.gov/search (no API key required).</summary>
public sealed class NasaImageLibraryClient(HttpClient httpClient) : INasaImageLibrary
{
    private const int MaxDescriptionLength = 4000;
    private const int MaxPageSize = 100;
    private const string PreviewRelation = "preview";

    public async Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(maxResults, 1, MaxPageSize);
        var requestUri = $"search?q={Uri.EscapeDataString(query)}&media_type=image&page=1&page_size={pageSize}";
        var response = await httpClient.GetFromJsonAsync<SearchResponse>(requestUri, cancellationToken) ?? new SearchResponse();

        var images = new List<NasaImage>(pageSize);
        foreach (var item in response.Collection?.Items ?? [])
        {
            var metadata = item.Data?.FirstOrDefault();
            if (metadata?.NasaId is null || metadata.Title is null) continue;

            var previewUrl = item.Links?.FirstOrDefault(link => link.Rel == PreviewRelation)?.Href ?? item.Links?.FirstOrDefault()?.Href;
            images.Add(new NasaImage(metadata.NasaId, metadata.Title, Truncate(metadata.Description, MaxDescriptionLength),
                previewUrl, metadata.Center, metadata.DateCreated));
            if (images.Count >= maxResults) break;
        }
        return images;
    }

    private static string? Truncate(string? text, int maxLength) =>
        text is null || text.Length <= maxLength ? text : text[..maxLength];

    internal sealed class SearchResponse
    {
        [JsonPropertyName("collection")] public CollectionDto? Collection { get; set; }
    }

    internal sealed class CollectionDto
    {
        [JsonPropertyName("items")] public List<ItemDto>? Items { get; set; }
    }

    internal sealed class ItemDto
    {
        [JsonPropertyName("data")] public List<DataDto>? Data { get; set; }
        [JsonPropertyName("links")] public List<LinkDto>? Links { get; set; }
    }

    internal sealed class DataDto
    {
        [JsonPropertyName("nasa_id")] public string? NasaId { get; set; }
        [JsonPropertyName("title")] public string? Title { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("center")] public string? Center { get; set; }
        [JsonPropertyName("date_created")] public DateTimeOffset? DateCreated { get; set; }
    }

    internal sealed class LinkDto
    {
        [JsonPropertyName("href")] public string? Href { get; set; }
        [JsonPropertyName("rel")] public string? Rel { get; set; }
    }
}
