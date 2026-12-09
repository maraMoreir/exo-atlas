using System.Globalization;
using ExoAtlas.Domain.Imports;
using ExoAtlas.Infrastructure.Caching;
using ExoAtlas.Infrastructure.Persistence;
using ExoAtlas.Infrastructure.Queries;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExoAtlas.Api.Endpoints;

public static class ExoplanetEndpoints
{
    public const int MaxMediaPerPlanet = 12;

    public static IEndpointRouteBuilder MapExoplanetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/exoplanets").WithTags("Exoplanets");

        group.MapGet("/", SearchAsync).WithName("SearchExoplanets");
        group.MapGet("/{id:int}", GetByIdAsync).WithName("GetExoplanet");
        group.MapPost("/compare", CompareAsync).WithName("CompareExoplanets");

        app.MapGet("/api/v1/import-runs/latest", LatestImportAsync).WithTags("Operations");
        return app;
    }

    private static async Task<Results<Ok<PagedResult<ExoplanetListItem>>, ValidationProblem>> SearchAsync(
        HttpRequest request, ExoplanetQueryService queries, ExoplanetReadCache cache, CancellationToken ct)
    {
        var (query, errors) = SearchQueryParser.Parse(request.Query);
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var result = await cache.GetOrCreateAsync("list", query.ToCacheKey(),
            async token => await queries.SearchAsync(query, token), ct);
        return TypedResults.Ok(result);
    }

    private static async Task<Results<Ok<ExoplanetDetail>, NotFound<ProblemDetails>>> GetByIdAsync(
        int id, ExoplanetQueryService queries, ExoplanetReadCache cache, CancellationToken ct)
    {
        var detail = await cache.GetOrCreateAsync("detail", id.ToString(CultureInfo.InvariantCulture),
            async token => await queries.GetAsync(id, MaxMediaPerPlanet, token), ct);
        return detail is null
            ? TypedResults.NotFound(new ProblemDetails { Title = "Exoplaneta não encontrado", Detail = $"Não existe exoplaneta com id {id}.", Status = 404 })
            : TypedResults.Ok(detail);
    }

    private static async Task<Results<Ok<CompareResult>, ValidationProblem, NotFound<ProblemDetails>>> CompareAsync(
        CompareRequest? request, ExoplanetQueryService queries, ExoplanetReadCache cache, CancellationToken ct)
    {
        var ids = request?.Ids ?? [];
        if (ids.Count is < 2 or > 4)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["ids"] = ["Informe de 2 a 4 ids de exoplanetas."] });
        if (ids.Distinct().Count() != ids.Count)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["ids"] = ["Os ids não podem se repetir."] });

        var includeEarth = request!.IncludeEarth;
        var includeJupiter = request.IncludeJupiter;
        var key = $"{string.Join('-', ids)}:e{(includeEarth ? 1 : 0)}j{(includeJupiter ? 1 : 0)}";

        var result = await cache.GetOrCreateAsync<CompareResult?>("compare", key, async token =>
        {
            var planets = await queries.GetManyAsync(ids.ToList(), token);
            if (planets.Count != ids.Count) return null;
            var ordered = ids.Select(id => planets.Single(p => p.Id == id)).ToList(); // keep the caller's order
            return ComparisonService.Build(ordered, includeEarth, includeJupiter);
        }, ct);

        if (result is null)
        {
            var found = (await queries.GetManyAsync(ids.ToList(), ct)).Select(p => p.Id).ToHashSet();
            var missing = ids.Where(i => !found.Contains(i));
            return TypedResults.NotFound(new ProblemDetails
            {
                Title = "Exoplaneta não encontrado",
                Detail = $"Ids inexistentes: {string.Join(", ", missing)}.",
                Status = 404,
            });
        }
        return TypedResults.Ok(result);
    }

    private static async Task<Results<Ok<ImportRun>, NoContent>> LatestImportAsync(ExoAtlasDbContext db, CancellationToken ct)
    {
        var run = await db.ImportRuns.AsNoTracking().OrderByDescending(r => r.Id).FirstOrDefaultAsync(ct);
        return run is null ? TypedResults.NoContent() : TypedResults.Ok(run);
    }
}
