using System.Globalization;
using ExoAtlas.Domain.Habitability;
using ExoAtlas.Infrastructure.Queries;
using Microsoft.Extensions.Primitives;

namespace ExoAtlas.Api.Endpoints;

public static class SearchQueryParser
{
    private const int DefaultPageSize = 20;
    private const int MaxSearchLength = 100;
    private const string DefaultSortField = "name";

    public static (ExoplanetSearchQuery Query, Dictionary<string, string[]> Errors) Parse(IQueryCollection queryString)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        int? ReadInteger(string key)
        {
            var rawValue = queryString[key].ToString();
            if (string.IsNullOrWhiteSpace(rawValue)) return null;
            if (int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)) return integer;
            errors[key] = [$"'{rawValue}' não é um inteiro válido."];
            return null;
        }

        double? ReadNumber(string key)
        {
            var rawValue = queryString[key].ToString();
            if (string.IsNullOrWhiteSpace(rawValue)) return null;
            if (double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)) return number;
            errors[key] = [$"'{rawValue}' não é um número válido."];
            return null;
        }

        List<string> ReadList(string key) =>
            queryString[key]
                .SelectMany(rawValue => (rawValue ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .ToList();

        void ValidateRange<TValue>(string minKey, TValue? minimum, string maxKey, TValue? maximum) where TValue : struct, IComparable<TValue>
        {
            if (minimum is { } lower && maximum is { } upper && lower.CompareTo(upper) > 0)
                errors[minKey] = [$"{minKey} deve ser menor ou igual a {maxKey}."];
        }

        var page = ReadInteger("page") ?? 1;
        if (page < 1) errors["page"] = ["page deve ser >= 1."];

        var pageSize = ReadInteger("pageSize") ?? DefaultPageSize;
        if (pageSize is < 1 or > ExoplanetSearchQuery.MaxPageSize)
            errors["pageSize"] = [$"pageSize deve estar entre 1 e {ExoplanetSearchQuery.MaxPageSize}."];

        var sortBy = ParseSortField(queryString["sortBy"], errors);
        var sortDirection = ParseSortDirection(queryString["sortDir"], errors);
        var distanceUnit = ParseDistanceUnit(queryString["distanceUnit"], errors);
        var habitabilityClasses = ParseHabitabilityClasses(ReadList("habitability"), errors);

        var query = new ExoplanetSearchQuery
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDirection,
            Search = queryString["search"].ToString() is { Length: > 0 } search ? search[..Math.Min(search.Length, MaxSearchLength)] : null,
            MinRadius = ReadNumber("minRadius"),
            MaxRadius = ReadNumber("maxRadius"),
            MinMass = ReadNumber("minMass"),
            MaxMass = ReadNumber("maxMass"),
            MinPeriod = ReadNumber("minPeriod"),
            MaxPeriod = ReadNumber("maxPeriod"),
            MinTemperature = ReadNumber("minTemp"),
            MaxTemperature = ReadNumber("maxTemp"),
            MinDistance = ReadNumber("minDistance"),
            MaxDistance = ReadNumber("maxDistance"),
            DistanceUnit = distanceUnit,
            MinHabitability = ReadNumber("minHabitability"),
            MaxHabitability = ReadNumber("maxHabitability"),
            MinDiscoveryYear = ReadInteger("minDiscoveryYear"),
            MaxDiscoveryYear = ReadInteger("maxDiscoveryYear"),
            DiscoveryMethods = ReadList("discoveryMethod"),
            HabitabilityClasses = habitabilityClasses,
            SpectralClasses = ReadList("spectralClass"),
        };

        ValidateRange("minRadius", query.MinRadius, "maxRadius", query.MaxRadius);
        ValidateRange("minMass", query.MinMass, "maxMass", query.MaxMass);
        ValidateRange("minPeriod", query.MinPeriod, "maxPeriod", query.MaxPeriod);
        ValidateRange("minTemp", query.MinTemperature, "maxTemp", query.MaxTemperature);
        ValidateRange("minDistance", query.MinDistance, "maxDistance", query.MaxDistance);
        ValidateRange("minHabitability", query.MinHabitability, "maxHabitability", query.MaxHabitability);
        ValidateRange("minDiscoveryYear", query.MinDiscoveryYear, "maxDiscoveryYear", query.MaxDiscoveryYear);

        return (query, errors);
    }

    private static string ParseSortField(StringValues rawValue, Dictionary<string, string[]> errors)
    {
        var requested = rawValue.ToString();
        if (string.IsNullOrWhiteSpace(requested)) return DefaultSortField;

        var canonical = ExoplanetSearchQuery.SortFields.FirstOrDefault(field => field.Equals(requested, StringComparison.OrdinalIgnoreCase));
        if (canonical is null)
            errors["sortBy"] = [$"Valores aceitos: {string.Join(", ", ExoplanetSearchQuery.SortFields)}."];
        return canonical ?? DefaultSortField;
    }

    private static SortDirection ParseSortDirection(StringValues rawValue, Dictionary<string, string[]> errors)
    {
        var requested = rawValue.ToString();
        if (string.IsNullOrWhiteSpace(requested)) return SortDirection.Asc;
        if (Enum.TryParse<SortDirection>(requested, ignoreCase: true, out var direction) && Enum.IsDefined(direction)) return direction;

        errors["sortDir"] = ["Valores aceitos: asc, desc."];
        return SortDirection.Asc;
    }

    private static DistanceUnit ParseDistanceUnit(StringValues rawValue, Dictionary<string, string[]> errors)
    {
        switch (rawValue.ToString().ToLowerInvariant())
        {
            case "" or "ly" or "lightyears":
                return DistanceUnit.LightYears;
            case "pc" or "parsecs":
                return DistanceUnit.Parsecs;
            default:
                errors["distanceUnit"] = ["Valores aceitos: ly, pc."];
                return DistanceUnit.LightYears;
        }
    }

    private static List<HabitabilityClass> ParseHabitabilityClasses(List<string> rawValues, Dictionary<string, string[]> errors)
    {
        var classes = new List<HabitabilityClass>();
        foreach (var rawValue in rawValues)
        {
            if (HabitabilityClassExtensions.TryParseLoose(rawValue, out var habitabilityClass))
                classes.Add(habitabilityClass);
            else
                errors["habitability"] = ["Valores aceitos: High, Moderate, Low, InsufficientData."];
        }
        return classes.Distinct().ToList();
    }
}
