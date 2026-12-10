using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ExoAtlas.Domain.Imports;
using ExoAtlas.Domain.Media;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExoAtlas.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"exoatlas-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:ExoAtlas", $"Data Source={_dbPath}");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
        builder.UseSetting("Cors:AllowedOrigins", "https://exoatlas.example");
    }

    public async Task InitializeAsync()
    {
        _ = Server;
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ExoAtlasDbContext>();
        await Fixtures.ImportSampleAsync(dbContext);
        dbContext.MediaAssets.Add(new MediaAsset { NasaId = "PIA1", Topic = "tess", Title = "TESS", DetailsUrl = "https://images.nasa.gov/details/PIA1", PreviewUrl = "https://img/tess.jpg", Rank = 0 });
        dbContext.MediaAssets.Add(new MediaAsset { NasaId = "PIA2", Topic = "illustration", Title = "Illustration", DetailsUrl = "https://images.nasa.gov/details/PIA2", Rank = 0 });
        dbContext.ImportRuns.Add(new ImportRun
        {
            Kind = ImportKind.File,
            Status = ImportStatus.Succeeded,
            StartedAt = DateTimeOffset.UtcNow,
            FinishedAt = DateTimeOffset.UtcNow,
            Error = "internal details",
        });
        await dbContext.SaveChangesAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var databaseFile in new[] { _dbPath, _dbPath + "-wal", _dbPath + "-shm" })
        {
            if (File.Exists(databaseFile)) File.Delete(databaseFile);
        }
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<int> IdOf(string name)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ExoAtlasDbContext>();
        return (await dbContext.Exoplanets.SingleAsync(planet => planet.Name == name)).Id;
    }

    [Fact]
    public async Task List_returns_page_with_total_count()
    {
        var json = await _client.GetFromJsonAsync<JsonElement>("/api/v1/exoplanets?pageSize=5&sortBy=radius&sortDir=desc");
        Assert.Equal(13, json.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, json.GetProperty("totalPages").GetInt32());
        var items = json.GetProperty("items");
        Assert.Equal(5, items.GetArrayLength());
        Assert.Equal("WASP-12 b", items[0].GetProperty("name").GetString());
        Assert.Equal("desc", json.GetProperty("sortDir").GetString(), ignoreCase: true);
    }

    [Fact]
    public async Task List_supports_combined_filters()
    {
        var json = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/exoplanets?discoveryMethod=Transit&habitability=High,Moderate&minTemp=200&maxTemp=300&maxDistance=20&distanceUnit=pc&sortBy=habitability&sortDir=desc");
        var names = json.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("name").GetString()).ToList();
        Assert.NotEmpty(names);
        Assert.All(json.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.InRange(item.GetProperty("equilibriumTempK").GetDouble(), 200, 300);
            Assert.InRange(item.GetProperty("distanceParsecs").GetDouble(), 0, 20);
        });
        Assert.Contains("TRAPPIST-1 e", names);
    }

    [Theory]
    [InlineData("sortBy=color")]
    [InlineData("pageSize=500")]
    [InlineData("minRadius=3&maxRadius=1")]
    [InlineData("minMass=abc")]
    [InlineData("habitability=Maybe")]
    [InlineData("sortDir=sideways")]
    public async Task List_rejects_invalid_parameters(string queryString)
    {
        var response = await _client.GetAsync($"/api/v1/exoplanets?{queryString}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Detail_includes_star_habitability_comparison_and_media()
    {
        var id = await IdOf("TOI-700 d");
        var json = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/exoplanets/{id}");
        Assert.Equal("TOI-700", json.GetProperty("hostStar").GetProperty("name").GetString());
        Assert.Equal("M", json.GetProperty("hostStar").GetProperty("spectralClass").GetString());
        Assert.Equal("High", json.GetProperty("habitability").GetProperty("class").GetString());
        Assert.True(json.GetProperty("comparison").GetProperty("radius").GetProperty("vsEarth").GetDouble() > 1);
        var media = json.GetProperty("media");
        Assert.Equal("tess", media[0].GetProperty("topic").GetString());
    }

    [Fact]
    public async Task Detail_reports_insufficient_data_explicitly()
    {
        var id = await IdOf("PSR B1257+12 c");
        var json = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/exoplanets/{id}");
        var habitability = json.GetProperty("habitability");
        Assert.Equal("Insufficient Data", habitability.GetProperty("label").GetString());
        Assert.Equal(JsonValueKind.Null, habitability.GetProperty("score").ValueKind);
        Assert.Contains("equilibriumTemperature", habitability.GetProperty("missingFields").EnumerateArray().Select(field => field.GetString()));
        Assert.Equal(JsonValueKind.Null, json.GetProperty("measurements").GetProperty("radiusEarth").ValueKind);
    }

    [Fact]
    public async Task Detail_unknown_id_is_404()
    {
        var response = await _client.GetAsync("/api/v1/exoplanets/999999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Compare_returns_normalized_matrix_with_earth_baseline()
    {
        var keplerId = await IdOf("Kepler-452 b");
        var waspId = await IdOf("WASP-12 b");
        var proximaId = await IdOf("Proxima Cen b");
        var response = await _client.PostAsJsonAsync("/api/v1/exoplanets/compare",
            new { ids = new[] { keplerId, waspId, proximaId }, includeEarth = true, includeJupiter = true });
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        var bodies = json.GetProperty("bodies").EnumerateArray().Select(body => body.GetProperty("name").GetString()).ToList();
        Assert.Equal(["Earth", "Kepler-452 b", "WASP-12 b", "Proxima Cen b", "Jupiter"], bodies);

        var metrics = json.GetProperty("metrics").EnumerateArray().ToList();
        var radius = metrics.Single(metric => metric.GetProperty("key").GetString() == "radius");
        var earthRadius = radius.GetProperty("values")[0];
        Assert.Equal(1, earthRadius.GetProperty("ratioToEarth").GetDouble());
        var proximaRadius = radius.GetProperty("values")[3];
        Assert.Equal(JsonValueKind.Null, proximaRadius.GetProperty("value").ValueKind);

        var matrix = json.GetProperty("matrix");
        Assert.Equal(metrics.Count, matrix.GetArrayLength());
        Assert.All(matrix.EnumerateArray(), row => Assert.Equal(5, row.GetArrayLength()));
    }

    [Theory]
    [InlineData("{\"ids\":[1]}")]
    [InlineData("{\"ids\":[1,2,3,4,5]}")]
    [InlineData("{\"ids\":[1,1]}")]
    [InlineData("{}")]
    public async Task Compare_validates_ids(string body)
    {
        var response = await _client.PostAsync("/api/v1/exoplanets/compare", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Compare_unknown_ids_is_404()
    {
        var keplerId = await IdOf("Kepler-452 b");
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var response = await _client.PostAsJsonAsync("/api/v1/exoplanets/compare", new { ids = new[] { keplerId, 999999 } });
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Contains("999999", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task Health_and_import_status()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health")).StatusCode);
        var importRun = await _client.GetFromJsonAsync<JsonElement>("/api/v1/import-runs/latest");
        Assert.Equal("Succeeded", importRun.GetProperty("status").GetString());
        Assert.True(importRun.GetProperty("hasError").GetBoolean());
        Assert.False(importRun.TryGetProperty("error", out _));
    }

    [Fact]
    public async Task Cors_allows_configured_origin_only()
    {
        var client = factory.CreateClient();

        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/v1/exoplanets?pageSize=1");
        allowed.Headers.Add("Origin", "https://exoatlas.example");
        var allowedResponse = await client.SendAsync(allowed);
        Assert.Equal("https://exoatlas.example", allowedResponse.Headers.GetValues("Access-Control-Allow-Origin").Single());

        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/v1/exoplanets/compare");
        preflight.Headers.Add("Origin", "https://exoatlas.example");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type");
        var preflightResponse = await client.SendAsync(preflight);
        Assert.True(preflightResponse.IsSuccessStatusCode);
        Assert.Contains("POST", preflightResponse.Headers.GetValues("Access-Control-Allow-Methods").Single());

        using var other = new HttpRequestMessage(HttpMethod.Get, "/api/v1/exoplanets?pageSize=1");
        other.Headers.Add("Origin", "https://evil.example");
        var rejected = await client.SendAsync(other);
        Assert.False(rejected.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
