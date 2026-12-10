using System.Globalization;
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
    private const int MinComparedPlanets = 2;
    private const int MaxComparedPlanets = 4;
    private const string PlanetNotFoundTitle = "Exoplaneta não encontrado";

    public static IEndpointRouteBuilder MapExoplanetEndpoints(this IEndpointRouteBuilder app)
    {
        var exoplanets = app.MapGroup("/api/v1/exoplanets").WithTags("Exoplanets");

        exoplanets.MapGet("/", SearchAsync).WithName("SearchExoplanets");
        exoplanets.MapGet("/{id:int}", GetByIdAsync).WithName("GetExoplanet");
        exoplanets.MapPost("/compare", CompareAsync).WithName("CompareExoplanets");

        app.MapGet("/api/v1/import-runs/latest", GetLatestImportRunAsync).WithTags("Operations");
        return app;
    }

    private static async Task<Results<Ok<PagedResult<ExoplanetListItem>>, ValidationProblem>> SearchAsync(
        HttpRequest request, ExoplanetQueryService queryService, ExoplanetReadCache readCache, CancellationToken cancellationToken)
    {
        var (searchQuery, errors) = SearchQueryParser.Parse(request.Query);
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var page = await readCache.GetOrCreateAsync(ReadCacheKind.List, searchQuery.ToCacheKey(),
            async factoryCancellation => await queryService.SearchAsync(searchQuery, factoryCancellation), cancellationToken);
        return TypedResults.Ok(page);
    }

    private static async Task<Results<Ok<ExoplanetDetail>, NotFound<ProblemDetails>>> GetByIdAsync(
        int id, ExoplanetQueryService queryService, ExoplanetReadCache readCache, CancellationToken cancellationToken)
    {
        var detail = await readCache.GetOrCreateAsync(ReadCacheKind.Detail, id.ToString(CultureInfo.InvariantCulture),
            async factoryCancellation => await queryService.GetAsync(id, MaxMediaPerPlanet, factoryCancellation), cancellationToken);

        return detail is null
            ? TypedResults.NotFound(NotFoundProblem($"Não existe exoplaneta com id {id}."))
            : TypedResults.Ok(detail);
    }

    private static async Task<Results<Ok<CompareResult>, ValidationProblem, NotFound<ProblemDetails>>> CompareAsync(
        CompareRequest? request, ExoplanetQueryService queryService, ExoplanetReadCache readCache, CancellationToken cancellationToken)
    {
        var ids = request?.Ids ?? [];
        if (ids.Count is < MinComparedPlanets or > MaxComparedPlanets)
            return IdsValidationProblem($"Informe de {MinComparedPlanets} a {MaxComparedPlanets} ids de exoplanetas.");
        if (ids.Distinct().Count() != ids.Count)
            return IdsValidationProblem("Os ids não podem se repetir.");

        var missingIds = await queryService.FindMissingIdsAsync(ids, cancellationToken);
        if (missingIds.Count > 0)
            return TypedResults.NotFound(NotFoundProblem($"Ids inexistentes: {string.Join(", ", missingIds)}."));

        var includeEarth = request!.IncludeEarth;
        var includeJupiter = request.IncludeJupiter;
        var cacheKey = $"{string.Join('-', ids)}:earth={includeEarth}:jupiter={includeJupiter}";

        var comparison = await readCache.GetOrCreateAsync(ReadCacheKind.Compare, cacheKey, async factoryCancellation =>
        {
            var planets = await queryService.GetManyAsync(ids, factoryCancellation);
            var planetsInRequestOrder = ids.Select(id => planets.Single(planet => planet.Id == id)).ToList();
            return ComparisonService.Build(planetsInRequestOrder, includeEarth, includeJupiter);
        }, cancellationToken);

        return TypedResults.Ok(comparison);
    }

    private static async Task<Results<Ok<ImportRunDto>, NoContent>> GetLatestImportRunAsync(
        ExoAtlasDbContext dbContext, CancellationToken cancellationToken)
    {
        var latestRun = await dbContext.ImportRuns.AsNoTracking()
            .OrderByDescending(importRun => importRun.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return latestRun is null ? TypedResults.NoContent() : TypedResults.Ok(ImportRunDto.From(latestRun));
    }

    private static ValidationProblem IdsValidationProblem(string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["ids"] = [message] });

    private static ProblemDetails NotFoundProblem(string detail) =>
        new() { Title = PlanetNotFoundTitle, Detail = detail, Status = StatusCodes.Status404NotFound };
}
