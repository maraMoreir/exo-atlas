using System.Globalization;
using System.Text;
using ExoAtlas.Domain.Habitability;

namespace ExoAtlas.Infrastructure.Queries;

public enum SortDirection { Asc, Desc }

public enum DistanceUnit { LightYears, Parsecs }

public sealed record ExoplanetSearchQuery
{
    public const int MaxPageSize = 100;

    public static readonly IReadOnlyList<string> SortFields =
        ["name", "radius", "mass", "period", "semiMajorAxis", "temperature", "insolation", "distance", "habitability", "discoveryYear"];

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string SortBy { get; init; } = "name";
    public SortDirection SortDir { get; init; } = SortDirection.Asc;

    public string? Search { get; init; }
    public double? MinRadius { get; init; }
    public double? MaxRadius { get; init; }
    public double? MinMass { get; init; }
    public double? MaxMass { get; init; }
    public double? MinPeriod { get; init; }
    public double? MaxPeriod { get; init; }
    public double? MinTemperature { get; init; }
    public double? MaxTemperature { get; init; }
    public double? MinDistance { get; init; }
    public double? MaxDistance { get; init; }
    public DistanceUnit DistanceUnit { get; init; } = DistanceUnit.LightYears;
    public double? MinHabitability { get; init; }
    public double? MaxHabitability { get; init; }
    public int? MinDiscoveryYear { get; init; }
    public int? MaxDiscoveryYear { get; init; }
    public IReadOnlyList<string> DiscoveryMethods { get; init; } = [];
    public IReadOnlyList<HabitabilityClass> HabitabilityClasses { get; init; } = [];
    public IReadOnlyList<string> SpectralClasses { get; init; } = [];

    public string ToCacheKey()
    {
        var builder = new StringBuilder();
        void Append(string name, object? value)
        {
            if (value is null) return;
            builder.Append(name).Append('=').Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append(';');
        }

        Append("page", Page);
        Append("pageSize", PageSize);
        Append("sortBy", SortBy.ToLowerInvariant());
        Append("sortDir", SortDir);
        Append("search", Search?.Trim().ToLowerInvariant());
        Append("minRadius", MinRadius);
        Append("maxRadius", MaxRadius);
        Append("minMass", MinMass);
        Append("maxMass", MaxMass);
        Append("minPeriod", MinPeriod);
        Append("maxPeriod", MaxPeriod);
        Append("minTemperature", MinTemperature);
        Append("maxTemperature", MaxTemperature);
        Append("minDistance", MinDistance);
        Append("maxDistance", MaxDistance);
        Append("distanceUnit", DistanceUnit);
        Append("minHabitability", MinHabitability);
        Append("maxHabitability", MaxHabitability);
        Append("minDiscoveryYear", MinDiscoveryYear);
        Append("maxDiscoveryYear", MaxDiscoveryYear);
        if (DiscoveryMethods.Count > 0)
            Append("discoveryMethods", string.Join('|', DiscoveryMethods.Select(method => method.ToLowerInvariant()).Order()));
        if (HabitabilityClasses.Count > 0)
            Append("habitabilityClasses", string.Join('|', HabitabilityClasses.Order()));
        if (SpectralClasses.Count > 0)
            Append("spectralClasses", string.Join('|', SpectralClasses.Select(spectralClass => spectralClass.ToUpperInvariant()).Order()));
        return builder.ToString();
    }
}
