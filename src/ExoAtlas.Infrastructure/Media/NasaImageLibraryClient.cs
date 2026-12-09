using System.Text.Json.Serialization;
using System.Net.Http.Json;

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
    Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int max, CancellationToken ct);
}

/// <summary>Client for https://images-api.nasa.gov/search (no API key required).</summary>
public sealed class NasaImageLibraryClient(HttpClient http) : INasaImageLibrary
{
    public async Task<IReadOnlyList<NasaImage>> SearchAsync(string query, int max, CancellationToken ct)
    {
        var pageSize = Math.Clamp(max, 1, 100);
        var url = $"search?q={Uri.EscapeDataString(query)}&media_type=image&page=1&page_size={pageSize}";
        var body = await http.GetFromJsonAsync<SearchResponse>(url, ct) ?? new SearchResponse();

        var result = new List<NasaImage>(pageSize);
        foreach (var item in body.Collection?.Items ?? [])
        {
            var data = item.Data?.FirstOrDefault();
            if (data?.NasaId is null || data.Title is null) continue;
            var preview = item.Links?.FirstOrDefault(l => l.Rel == "preview")?.Href ?? item.Links?.FirstOrDefault()?.Href;
            result.Add(new NasaImage(data.NasaId, data.Title, Truncate(data.Description, 4000), preview, data.Center, data.DateCreated));
            if (result.Count >= max) break;
        }
        return result;
    }

    private static string? Truncate(string? s, int n) => s is null || s.Length <= n ? s : s[..n];

    internal sealed class SearchResponse { [JsonPropertyName("collection")] public CollectionDto? Collection { get; set; } }
    internal sealed class CollectionDto { [JsonPropertyName("items")] public List<ItemDto>? Items { get; set; } }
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
