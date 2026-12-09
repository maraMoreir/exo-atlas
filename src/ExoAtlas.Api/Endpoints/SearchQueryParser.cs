using System.Globalization;
using ExoAtlas.Domain.Habitability;
using ExoAtlas.Infrastructure.Queries;

namespace ExoAtlas.Api.Endpoints;

/// <summary>Parses and validates the list query string into an <see cref="ExoplanetSearchQuery"/>; returns field errors for a 400.</summary>
public static class SearchQueryParser
{
    public static (ExoplanetSearchQuery Query, Dictionary<string, string[]> Errors) Parse(IQueryCollection qs)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        int? Int(string key)
        {
            var raw = qs[key].ToString();
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)) return v;
            errors[key] = [$"'{raw}' não é um inteiro válido."];
            return null;
        }
        double? Num(string key)
        {
            var raw = qs[key].ToString();
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)) return v;
            errors[key] = [$"'{raw}' não é um número válido."];
            return null;
        }
        List<string> List(string key) =>
            qs[key].SelectMany(v => (v ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
        void Range(string minKey, double? min, string maxKey, double? max)
        {
            if (min is { } a && max is { } b && a > b) errors[minKey] = [$"{minKey} deve ser menor ou igual a {maxKey}."];
        }

        var page = Int("page") ?? 1;
        if (page < 1) errors["page"] = ["page deve ser >= 1."];
        var pageSize = Int("pageSize") ?? 20;
        if (pageSize is < 1 or > ExoplanetSearchQuery.MaxPageSize) errors["pageSize"] = [$"pageSize deve estar entre 1 e {ExoplanetSearchQuery.MaxPageSize}."];

        var sortBy = qs["sortBy"].ToString();
        if (string.IsNullOrWhiteSpace(sortBy)) sortBy = "name";
        var canonicalSort = ExoplanetSearchQuery.SortFields.FirstOrDefault(f => f.Equals(sortBy, StringComparison.OrdinalIgnoreCase));
        if (canonicalSort is null) errors["sortBy"] = [$"Valores aceitos: {string.Join(", ", ExoplanetSearchQuery.SortFields)}."];

        var sortDirRaw = qs["sortDir"].ToString();
        var sortDir = SortDirection.Asc;
        if (!string.IsNullOrWhiteSpace(sortDirRaw) && !Enum.TryParse(sortDirRaw, ignoreCase: true, out sortDir))
            errors["sortDir"] = ["Valores aceitos: asc, desc."];

        var unitRaw = qs["distanceUnit"].ToString().ToLowerInvariant();
        var unit = unitRaw switch
        {
            "" or "ly" or "lightyears" => DistanceUnit.LightYears,
            "pc" or "parsecs" => DistanceUnit.Parsecs,
            _ => (DistanceUnit?)null,
        };
        if (unit is null) errors["distanceUnit"] = ["Valores aceitos: ly, pc."];

        var classes = new List<HabitabilityClass>();
        foreach (var c in List("habitability"))
        {
            if (HabitabilityClassExtensions.TryParseLoose(c, out var hc)) classes.Add(hc);
            else errors["habitability"] = ["Valores aceitos: High, Moderate, Low, InsufficientData."];
        }

        var query = new ExoplanetSearchQuery
        {
            Page = page,
            PageSize = pageSize,
            SortBy = canonicalSort ?? "name",
            SortDir = sortDir,
            Search = qs["search"].ToString() is { Length: > 0 } s ? s[..Math.Min(s.Length, 100)] : null,
            MinRadius = Num("minRadius"),
            MaxRadius = Num("maxRadius"),
            MinMass = Num("minMass"),
            MaxMass = Num("maxMass"),
            MinPeriod = Num("minPeriod"),
            MaxPeriod = Num("maxPeriod"),
            MinTemperature = Num("minTemp"),
            MaxTemperature = Num("maxTemp"),
            MinDistance = Num("minDistance"),
            MaxDistance = Num("maxDistance"),
            DistanceUnit = unit ?? DistanceUnit.LightYears,
            MinHabitability = Num("minHabitability"),
            MaxHabitability = Num("maxHabitability"),
            MinDiscoveryYear = Int("minDiscoveryYear"),
            MaxDiscoveryYear = Int("maxDiscoveryYear"),
            DiscoveryMethods = List("discoveryMethod"),
            HabitabilityClasses = classes.Distinct().ToList(),
            SpectralClasses = List("spectralClass"),
        };

        Range("minRadius", query.MinRadius, "maxRadius", query.MaxRadius);
        Range("minMass", query.MinMass, "maxMass", query.MaxMass);
        Range("minPeriod", query.MinPeriod, "maxPeriod", query.MaxPeriod);
        Range("minTemp", query.MinTemperature, "maxTemp", query.MaxTemperature);
        Range("minDistance", query.MinDistance, "maxDistance", query.MaxDistance);
        Range("minHabitability", query.MinHabitability, "maxHabitability", query.MaxHabitability);
        Range("minDiscoveryYear", query.MinDiscoveryYear, "maxDiscoveryYear", query.MaxDiscoveryYear);

        return (query, errors);
    }
}
