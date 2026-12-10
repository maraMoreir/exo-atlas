using System.Linq.Expressions;
using ExoAtlas.Domain.Habitability;
using ExoAtlas.Domain.Planets;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExoAtlas.Infrastructure.Queries;

public sealed class ExoplanetQueryService(ExoAtlasDbContext dbContext)
{
    public async Task<PagedResult<ExoplanetListItem>> SearchAsync(ExoplanetSearchQuery searchQuery, CancellationToken cancellationToken)
    {
        var filtered = ApplyFilters(dbContext.Exoplanets.AsNoTracking(), searchQuery);
        var totalCount = await filtered.CountAsync(cancellationToken);

        var pageRows = await ApplySort(filtered, searchQuery.SortBy, searchQuery.SortDir == SortDirection.Desc)
            .Skip((searchQuery.Page - 1) * searchQuery.PageSize)
            .Take(searchQuery.PageSize)
            .Select(planet => new
            {
                planet.Id,
                planet.Name,
                HostStarName = planet.HostStar.Name,
                planet.HostStar.SpectralType,
                planet.DiscoveryMethod,
                planet.DiscoveryYear,
                planet.RadiusEarth,
                planet.MassEarth,
                planet.OrbitalPeriodDays,
                planet.SemiMajorAxisAu,
                planet.EquilibriumTempK,
                planet.InsolationEarth,
                planet.DistanceLightYears,
                planet.DistanceParsecs,
                planet.HabitabilityValue,
                planet.HabitabilityClass,
                planet.RadiusVsEarth,
                planet.MassVsEarth,
                planet.MediaTopics,
            })
            .ToListAsync(cancellationToken);

        var primaryTopics = pageRows.Select(row => PrimaryTopic(row.MediaTopics)).OfType<string>().Distinct().ToList();
        var thumbnailByTopic = await LoadThumbnailsAsync(primaryTopics, cancellationToken);

        var items = pageRows
            .Select(row => new ExoplanetListItem(
                row.Id, row.Name, row.HostStarName, row.SpectralType, row.DiscoveryMethod, row.DiscoveryYear,
                row.RadiusEarth, row.MassEarth, row.OrbitalPeriodDays, row.SemiMajorAxisAu, row.EquilibriumTempK, row.InsolationEarth,
                row.DistanceLightYears, row.DistanceParsecs, row.HabitabilityValue, row.HabitabilityClass, row.HabitabilityClass.Label,
                row.RadiusVsEarth, row.MassVsEarth,
                PrimaryTopic(row.MediaTopics) is { } topic && thumbnailByTopic.TryGetValue(topic, out var thumbnailUrl) ? thumbnailUrl : null))
            .ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)searchQuery.PageSize);
        return new PagedResult<ExoplanetListItem>(
            items, searchQuery.Page, searchQuery.PageSize, totalCount, totalPages, searchQuery.SortBy, searchQuery.SortDir);
    }

    public async Task<ExoplanetDetail?> GetAsync(int id, int maxMedia, CancellationToken cancellationToken)
    {
        var planet = await dbContext.Exoplanets.AsNoTracking()
            .Include(exoplanet => exoplanet.HostStar)
            .SingleOrDefaultAsync(exoplanet => exoplanet.Id == id, cancellationToken);
        if (planet is null) return null;

        var media = await LoadMediaAsync(planet.MediaTopicList, maxMedia, cancellationToken);
        var star = planet.HostStar;

        return new ExoplanetDetail(
            planet.Id, planet.Name, planet.DiscoveryMethod, planet.DiscoveryYear, planet.DiscoveryFacility,
            new MeasurementsDto(planet.RadiusEarth, planet.MassEarth, planet.OrbitalPeriodDays, planet.SemiMajorAxisAu, planet.Eccentricity,
                planet.EquilibriumTempK, planet.InsolationEarth, planet.DistanceParsecs, planet.DistanceLightYears,
                string.IsNullOrEmpty(planet.DerivedFields) ? [] : planet.DerivedFields.Split(',')),
            new HostStarDto(star.Id, star.Name, star.SpectralType, star.SpectralClass, star.EffectiveTempK, star.RadiusSun, star.MassSun,
                star.LuminositySun, star.Metallicity, star.DistanceParsecs, star.DistanceLightYears, star.RightAscensionDeg,
                star.DeclinationDeg, star.StarsInSystem, star.PlanetsInSystem),
            HabitabilityDto.From(planet.Habitability),
            HabitabilityDto.Disclaimer,
            planet.Comparison,
            media,
            planet.SourceUpdatedAt,
            planet.ImportedAt);
    }

    public Task<List<Exoplanet>> GetManyAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        dbContext.Exoplanets.AsNoTracking()
            .Include(planet => planet.HostStar)
            .Where(planet => ids.Contains(planet.Id))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> FindMissingIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        var existingIds = await dbContext.Exoplanets.AsNoTracking()
            .Where(planet => ids.Contains(planet.Id))
            .Select(planet => planet.Id)
            .ToListAsync(cancellationToken);
        return ids.Except(existingIds).ToList();
    }

    internal static IQueryable<Exoplanet> ApplyFilters(IQueryable<Exoplanet> query, ExoplanetSearchQuery filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(planet => planet.SearchName.Contains(term) || planet.HostStar.Name.ToLower().Contains(term));
        }

        if (filter.MinRadius is { } minRadius) query = query.Where(planet => planet.RadiusEarth >= minRadius);
        if (filter.MaxRadius is { } maxRadius) query = query.Where(planet => planet.RadiusEarth <= maxRadius);
        if (filter.MinMass is { } minMass) query = query.Where(planet => planet.MassEarth >= minMass);
        if (filter.MaxMass is { } maxMass) query = query.Where(planet => planet.MassEarth <= maxMass);
        if (filter.MinPeriod is { } minPeriod) query = query.Where(planet => planet.OrbitalPeriodDays >= minPeriod);
        if (filter.MaxPeriod is { } maxPeriod) query = query.Where(planet => planet.OrbitalPeriodDays <= maxPeriod);
        if (filter.MinTemperature is { } minTemperature) query = query.Where(planet => planet.EquilibriumTempK >= minTemperature);
        if (filter.MaxTemperature is { } maxTemperature) query = query.Where(planet => planet.EquilibriumTempK <= maxTemperature);
        if (filter.DistanceUnit == DistanceUnit.Parsecs)
        {
            if (filter.MinDistance is { } minParsecs) query = query.Where(planet => planet.DistanceParsecs >= minParsecs);
            if (filter.MaxDistance is { } maxParsecs) query = query.Where(planet => planet.DistanceParsecs <= maxParsecs);
        }
        else
        {
            if (filter.MinDistance is { } minLightYears) query = query.Where(planet => planet.DistanceLightYears >= minLightYears);
            if (filter.MaxDistance is { } maxLightYears) query = query.Where(planet => planet.DistanceLightYears <= maxLightYears);
        }
        if (filter.MinHabitability is { } minHabitability) query = query.Where(planet => planet.HabitabilityValue >= minHabitability);
        if (filter.MaxHabitability is { } maxHabitability) query = query.Where(planet => planet.HabitabilityValue <= maxHabitability);
        if (filter.MinDiscoveryYear is { } minYear) query = query.Where(planet => planet.DiscoveryYear >= minYear);
        if (filter.MaxDiscoveryYear is { } maxYear) query = query.Where(planet => planet.DiscoveryYear <= maxYear);

        if (filter.DiscoveryMethods.Count > 0)
        {
            var methods = filter.DiscoveryMethods.Select(method => method.ToLowerInvariant()).ToList();
            query = query.Where(planet => planet.DiscoveryMethod != null && methods.Contains(planet.DiscoveryMethod.ToLower()));
        }
        if (filter.HabitabilityClasses.Count > 0)
        {
            var classes = filter.HabitabilityClasses.ToList();
            query = query.Where(planet => classes.Contains(planet.HabitabilityClass));
        }
        if (filter.SpectralClasses.Count > 0)
        {
            var spectralClasses = filter.SpectralClasses.Select(spectralClass => spectralClass.ToUpperInvariant()).ToList();
            query = query.Where(planet => planet.HostStar.SpectralClass != null && spectralClasses.Contains(planet.HostStar.SpectralClass));
        }
        return query;
    }

    /// <summary>Whitelisted dynamic sort. Unknown values always sort last; Id breaks ties for stable paging.</summary>
    internal static IOrderedQueryable<Exoplanet> ApplySort(IQueryable<Exoplanet> query, string sortBy, bool descending)
    {
        var ordered = sortBy.ToLowerInvariant() switch
        {
            "radius" => OrderByNullsLast(query, planet => planet.RadiusEarth, descending),
            "mass" => OrderByNullsLast(query, planet => planet.MassEarth, descending),
            "period" => OrderByNullsLast(query, planet => planet.OrbitalPeriodDays, descending),
            "semimajoraxis" => OrderByNullsLast(query, planet => planet.SemiMajorAxisAu, descending),
            "temperature" => OrderByNullsLast(query, planet => planet.EquilibriumTempK, descending),
            "insolation" => OrderByNullsLast(query, planet => planet.InsolationEarth, descending),
            "distance" => OrderByNullsLast(query, planet => planet.DistanceLightYears, descending),
            "habitability" => OrderByNullsLast(query, planet => planet.HabitabilityValue, descending),
            "discoveryyear" => OrderByNullsLast(query, planet => planet.DiscoveryYear, descending),
            _ => descending ? query.OrderByDescending(planet => planet.Name) : query.OrderBy(planet => planet.Name),
        };
        return ordered.ThenBy(planet => planet.Id);
    }

    private static IOrderedQueryable<Exoplanet> OrderByNullsLast<TValue>(
        IQueryable<Exoplanet> query,
        Expression<Func<Exoplanet, TValue?>> keySelector,
        bool descending) where TValue : struct
    {
        var isNull = Expression.Lambda<Func<Exoplanet, bool>>(
            Expression.Equal(keySelector.Body, Expression.Constant(null, typeof(TValue?))),
            keySelector.Parameters);
        var knownValuesFirst = query.OrderBy(isNull);
        return descending ? knownValuesFirst.ThenByDescending(keySelector) : knownValuesFirst.ThenBy(keySelector);
    }

    private async Task<Dictionary<string, string?>> LoadThumbnailsAsync(List<string> topics, CancellationToken cancellationToken)
    {
        if (topics.Count == 0) return [];
        return await dbContext.MediaAssets.AsNoTracking()
            .Where(asset => asset.Rank == 0 && topics.Contains(asset.Topic))
            .ToDictionaryAsync(asset => asset.Topic, asset => asset.PreviewUrl, cancellationToken);
    }

    private async Task<List<MediaDto>> LoadMediaAsync(IReadOnlyList<string> topics, int maxMedia, CancellationToken cancellationToken)
    {
        if (topics.Count == 0) return [];

        var assets = await dbContext.MediaAssets.AsNoTracking()
            .Where(asset => topics.Contains(asset.Topic))
            .OrderBy(asset => asset.Rank)
            .Take(maxMedia * topics.Count)
            .ToListAsync(cancellationToken);

        return assets
            .OrderBy(asset => TopicPriority(topics, asset.Topic))
            .ThenBy(asset => asset.Rank)
            .Take(maxMedia)
            .Select(asset => new MediaDto(asset.NasaId, asset.Topic, asset.Title, asset.Description, asset.PreviewUrl,
                asset.DetailsUrl, asset.Center, asset.DateCreated))
            .ToList();
    }

    private static string? PrimaryTopic(string? topicsCsv) =>
        string.IsNullOrEmpty(topicsCsv) ? null : topicsCsv.Split(',', 2)[0];

    private static int TopicPriority(IReadOnlyList<string> topics, string topic)
    {
        for (var position = 0; position < topics.Count; position++)
        {
            if (topics[position] == topic) return position;
        }
        return int.MaxValue;
    }
}
