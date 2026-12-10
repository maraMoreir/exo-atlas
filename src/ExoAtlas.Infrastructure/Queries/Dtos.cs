using ExoAtlas.Domain.Comparison;
using ExoAtlas.Domain.Habitability;
using ExoAtlas.Domain.Imports;

namespace ExoAtlas.Infrastructure.Queries;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages, string SortBy, SortDirection SortDir);

public sealed record HabitabilityDto(
    double? Score,
    HabitabilityClass Class,
    string Label,
    double? TemperatureComponent,
    double? InsolationComponent,
    double? SizeComponent,
    IReadOnlyList<string> MissingFields)
{
    public const string Disclaimer = "Índice heurístico e educacional; não é uma probabilidade científica de habitabilidade.";

    public static HabitabilityDto From(HabitabilityScore score) =>
        new(score.Value, score.Class, score.Label, score.TemperatureComponent, score.InsolationComponent, score.SizeComponent, score.MissingFields);
}

public sealed record MediaDto(string NasaId, string Topic, string Title, string? Description, string? PreviewUrl, string DetailsUrl, string? Center, DateTimeOffset? DateCreated);

public sealed record ExoplanetListItem(
    int Id,
    string Name,
    string HostStar,
    string? SpectralType,
    string? DiscoveryMethod,
    int? DiscoveryYear,
    double? RadiusEarth,
    double? MassEarth,
    double? OrbitalPeriodDays,
    double? SemiMajorAxisAu,
    double? EquilibriumTempK,
    double? InsolationEarth,
    double? DistanceLightYears,
    double? DistanceParsecs,
    double? HabitabilityScore,
    HabitabilityClass HabitabilityClass,
    string HabitabilityLabel,
    double? RadiusVsEarth,
    double? MassVsEarth,
    string? ThumbnailUrl);

public sealed record HostStarDto(
    int Id, string Name, string? SpectralType, string? SpectralClass, double? EffectiveTempK, double? RadiusSun, double? MassSun,
    double? LuminositySun, double? Metallicity, double? DistanceParsecs, double? DistanceLightYears,
    double? RightAscensionDeg, double? DeclinationDeg, int? StarsInSystem, int? PlanetsInSystem);

public sealed record MeasurementsDto(
    double? RadiusEarth, double? MassEarth, double? OrbitalPeriodDays, double? SemiMajorAxisAu, double? Eccentricity,
    double? EquilibriumTempK, double? InsolationEarth, double? DistanceParsecs, double? DistanceLightYears,
    IReadOnlyList<string> DerivedFields);

public sealed record ExoplanetDetail(
    int Id,
    string Name,
    string? DiscoveryMethod,
    int? DiscoveryYear,
    string? DiscoveryFacility,
    MeasurementsDto Measurements,
    HostStarDto HostStar,
    HabitabilityDto Habitability,
    string HabitabilityDisclaimer,
    ComparisonMetrics Comparison,
    IReadOnlyList<MediaDto> Media,
    DateTimeOffset? SourceUpdatedAt,
    DateTimeOffset ImportedAt);

public sealed record CompareRequest(IReadOnlyList<int>? Ids, bool IncludeEarth = true, bool IncludeJupiter = false);

public sealed record CompareBody(string Id, string Name, string Kind);

public sealed record CompareValue(string BodyId, double? Value, double? RatioToEarth, double? Normalized);

public sealed record CompareMetric(string Key, string Label, string Unit, string Scale, IReadOnlyList<CompareValue> Values);

/// <summary>
/// Comparison matrix ready for charts. <see cref="Matrix"/>[metric][body] holds normalized (0–1) values
/// in the same order as <see cref="Metrics"/> and <see cref="Bodies"/>; null means the value is unknown.
/// </summary>
public sealed record CompareResult(IReadOnlyList<CompareBody> Bodies, IReadOnlyList<CompareMetric> Metrics, IReadOnlyList<IReadOnlyList<double?>> Matrix);

public sealed record ImportRunDto(
    int Id,
    ImportKind Kind,
    ImportStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    int RowsRead,
    int RowsRejected,
    int PlanetsInserted,
    int PlanetsUpdated,
    int MediaTopicsSucceeded,
    int MediaTopicsFailed,
    bool HasError)
{
    public static ImportRunDto From(ImportRun importRun) => new(
        importRun.Id, importRun.Kind, importRun.Status, importRun.StartedAt, importRun.FinishedAt,
        importRun.RowsRead, importRun.RowsRejected, importRun.PlanetsInserted, importRun.PlanetsUpdated,
        importRun.MediaTopicsSucceeded, importRun.MediaTopicsFailed, importRun.Error is not null);
}
