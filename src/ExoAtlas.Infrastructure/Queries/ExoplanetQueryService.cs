using System.Linq.Expressions;
using ExoAtlas.Domain.Habitability;
using ExoAtlas.Domain.Planets;
using ExoAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExoAtlas.Infrastructure.Queries;

public sealed class ExoplanetQueryService(ExoAtlasDbContext db)
{
    public async Task<PagedResult<ExoplanetListItem>> SearchAsync(ExoplanetSearchQuery q, CancellationToken ct)
    {
        var query = ApplyFilters(db.Exoplanets.AsNoTracking(), q);
        var total = await query.CountAsync(ct);

        var page = await ApplySort(query, q.SortBy, q.SortDir == SortDirection.Desc)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(p => new
            {
                p.Id, p.Name, Host = p.HostStar.Name, p.HostStar.SpectralType, p.DiscoveryMethod, p.DiscoveryYear,
                p.RadiusEarth, p.MassEarth, p.OrbitalPeriodDays, p.SemiMajorAxisAu, p.EquilibriumTempK, p.InsolationEarth,
                p.DistanceLightYears, p.DistanceParsecs, p.HabitabilityValue, p.HabitabilityClass, p.RadiusVsEarth, p.MassVsEarth, p.MediaTopics,
            })
            .ToListAsync(ct);

        // One extra query for card thumbnails: the top-ranked asset of each planet's primary topic.
        var primaryTopics = page.Select(p => PrimaryTopic(p.MediaTopics)).OfType<string>().Distinct().ToList();
        var thumbs = primaryTopics.Count == 0 ? [] : await db.MediaAssets.AsNoTracking()
            .Where(m => m.Rank == 0 && primaryTopics.Contains(m.Topic))
            .ToDictionaryAsync(m => m.Topic, m => m.PreviewUrl, ct);

        var items = page.Select(p => new ExoplanetListItem(
            p.Id, p.Name, p.Host, p.SpectralType, p.DiscoveryMethod, p.DiscoveryYear,
            p.RadiusEarth, p.MassEarth, p.OrbitalPeriodDays, p.SemiMajorAxisAu, p.EquilibriumTempK, p.InsolationEarth,
            p.DistanceLightYears, p.DistanceParsecs, p.HabitabilityValue, p.HabitabilityClass, p.HabitabilityClass.Label,
            p.RadiusVsEarth, p.MassVsEarth,
            PrimaryTopic(p.MediaTopics) is { } t && thumbs.TryGetValue(t, out var url) ? url : null)).ToList();

        var totalPages = (int)Math.Ceiling(total / (double)q.PageSize);
        return new PagedResult<ExoplanetListItem>(items, q.Page, q.PageSize, total, totalPages, q.SortBy, q.SortDir);
    }

    public async Task<ExoplanetDetail?> GetAsync(int id, int maxMedia, CancellationToken ct)
    {
        var p = await db.Exoplanets.AsNoTracking().Include(x => x.HostStar).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return null;

        var topics = p.MediaTopicList;
        var assets = topics.Count == 0 ? [] : await db.MediaAssets.AsNoTracking()
            .Where(m => topics.Contains(m.Topic))
            .OrderBy(m => m.Rank)
            .Take(maxMedia * topics.Count)
            .ToListAsync(ct);
        // Most specific topic first (Resolve() order), then NASA relevance rank.
        var media = assets
            .OrderBy(m => IndexOf(topics, m.Topic)).ThenBy(m => m.Rank)
            .Take(maxMedia)
            .Select(m => new MediaDto(m.NasaId, m.Topic, m.Title, m.Description, m.PreviewUrl, m.DetailsUrl, m.Center, m.DateCreated))
            .ToList();

        var s = p.HostStar;
        return new ExoplanetDetail(
            p.Id, p.Name, p.DiscoveryMethod, p.DiscoveryYear, p.DiscoveryFacility,
            new MeasurementsDto(p.RadiusEarth, p.MassEarth, p.OrbitalPeriodDays, p.SemiMajorAxisAu, p.Eccentricity,
                p.EquilibriumTempK, p.InsolationEarth, p.DistanceParsecs, p.DistanceLightYears,
                string.IsNullOrEmpty(p.DerivedFields) ? [] : p.DerivedFields.Split(',')),
            new HostStarDto(s.Id, s.Name, s.SpectralType, s.SpectralClass, s.EffectiveTempK, s.RadiusSun, s.MassSun, s.LuminositySun,
                s.Metallicity, s.DistanceParsecs, s.DistanceLightYears, s.RightAscensionDeg, s.DeclinationDeg, s.StarsInSystem, s.PlanetsInSystem),
            HabitabilityDto.From(p.Habitability),
            HabitabilityDto.Disclaimer,
            p.Comparison,
            media,
            p.SourceUpdatedAt,
            p.ImportedAt);
    }

    public Task<List<Exoplanet>> GetManyAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        db.Exoplanets.AsNoTracking().Include(p => p.HostStar).Where(p => ids.Contains(p.Id)).ToListAsync(ct);

    internal static IQueryable<Exoplanet> ApplyFilters(IQueryable<Exoplanet> q, ExoplanetSearchQuery f)
    {
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var term = f.Search.Trim().ToLowerInvariant();
            q = q.Where(p => p.SearchName.Contains(term) || p.HostStar.Name.ToLower().Contains(term));
        }

        // A range filter only matches planets whose value is known (null never satisfies a bound).
        if (f.MinRadius is { } r0) q = q.Where(p => p.RadiusEarth >= r0);
        if (f.MaxRadius is { } r1) q = q.Where(p => p.RadiusEarth <= r1);
        if (f.MinMass is { } m0) q = q.Where(p => p.MassEarth >= m0);
        if (f.MaxMass is { } m1) q = q.Where(p => p.MassEarth <= m1);
        if (f.MinPeriod is { } o0) q = q.Where(p => p.OrbitalPeriodDays >= o0);
        if (f.MaxPeriod is { } o1) q = q.Where(p => p.OrbitalPeriodDays <= o1);
        if (f.MinTemperature is { } t0) q = q.Where(p => p.EquilibriumTempK >= t0);
        if (f.MaxTemperature is { } t1) q = q.Where(p => p.EquilibriumTempK <= t1);
        if (f.DistanceUnit == DistanceUnit.Parsecs)
        {
            if (f.MinDistance is { } d0) q = q.Where(p => p.DistanceParsecs >= d0);
            if (f.MaxDistance is { } d1) q = q.Where(p => p.DistanceParsecs <= d1);
        }
        else
        {
            if (f.MinDistance is { } d0) q = q.Where(p => p.DistanceLightYears >= d0);
            if (f.MaxDistance is { } d1) q = q.Where(p => p.DistanceLightYears <= d1);
        }
        if (f.MinHabitability is { } h0) q = q.Where(p => p.HabitabilityValue >= h0);
        if (f.MaxHabitability is { } h1) q = q.Where(p => p.HabitabilityValue <= h1);
        if (f.MinDiscoveryYear is { } y0) q = q.Where(p => p.DiscoveryYear >= y0);
        if (f.MaxDiscoveryYear is { } y1) q = q.Where(p => p.DiscoveryYear <= y1);

        if (f.DiscoveryMethods.Count > 0)
        {
            var methods = f.DiscoveryMethods.Select(m => m.ToLowerInvariant()).ToList();
            q = q.Where(p => p.DiscoveryMethod != null && methods.Contains(p.DiscoveryMethod.ToLower()));
        }
        if (f.HabitabilityClasses.Count > 0)
        {
            var classes = f.HabitabilityClasses.ToList();
            q = q.Where(p => classes.Contains(p.HabitabilityClass));
        }
        if (f.SpectralClasses.Count > 0)
        {
            var sc = f.SpectralClasses.Select(s => s.ToUpperInvariant()).ToList();
            q = q.Where(p => p.HostStar.SpectralClass != null && sc.Contains(p.HostStar.SpectralClass));
        }
        return q;
    }

    /// <summary>Whitelisted dynamic sort. Unknown values always sort last; Id is the tiebreaker for stable paging.</summary>
    internal static IOrderedQueryable<Exoplanet> ApplySort(IQueryable<Exoplanet> q, string sortBy, bool desc)
    {
        var ordered = sortBy.ToLowerInvariant() switch
        {
            "radius" => NullsLast(q, p => p.RadiusEarth, desc),
            "mass" => NullsLast(q, p => p.MassEarth, desc),
            "period" => NullsLast(q, p => p.OrbitalPeriodDays, desc),
            "semimajoraxis" => NullsLast(q, p => p.SemiMajorAxisAu, desc),
            "temperature" => NullsLast(q, p => p.EquilibriumTempK, desc),
            "insolation" => NullsLast(q, p => p.InsolationEarth, desc),
            "distance" => NullsLast(q, p => p.DistanceLightYears, desc),
            "habitability" => NullsLast(q, p => p.HabitabilityValue, desc),
            "discoveryyear" => NullsLast(q, p => p.DiscoveryYear, desc),
            _ => desc ? q.OrderByDescending(p => p.Name) : q.OrderBy(p => p.Name),
        };
        return ordered.ThenBy(p => p.Id);
    }

    private static IOrderedQueryable<Exoplanet> NullsLast<T>(IQueryable<Exoplanet> q, Expression<Func<Exoplanet, T?>> key, bool desc) where T : struct
    {
        var isNull = Expression.Lambda<Func<Exoplanet, bool>>(
            Expression.Equal(key.Body, Expression.Constant(null, typeof(T?))), key.Parameters);
        var o = q.OrderBy(isNull); // false (has value) before true (null)
        return desc ? o.ThenByDescending(key) : o.ThenBy(key);
    }

    private static string? PrimaryTopic(string? topics) =>
        string.IsNullOrEmpty(topics) ? null : topics.Split(',', 2)[0];

    private static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (var i = 0; i < list.Count; i++) if (list[i] == value) return i;
        return int.MaxValue;
    }
}
