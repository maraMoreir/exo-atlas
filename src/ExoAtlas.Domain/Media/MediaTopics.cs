using ExoAtlas.Domain.Habitability;

namespace ExoAtlas.Domain.Media;

public sealed record MediaTopic(string Key, string SearchQuery);

/// <summary>
/// Fixed set of visual topics fetched in batch by the worker. Planets are associated to topics
/// at import time, so detail pages never hit the NASA API during a user request.
/// </summary>
public static class MediaTopics
{
    public static readonly MediaTopic Kepler = new("kepler", "Kepler space telescope");
    public static readonly MediaTopic K2 = new("k2", "Kepler K2 mission");
    public static readonly MediaTopic Tess = new("tess", "TESS Transiting Exoplanet Survey Satellite");
    public static readonly MediaTopic Webb = new("jwst", "James Webb Space Telescope exoplanet");
    public static readonly MediaTopic Hubble = new("hubble", "Hubble exoplanet");
    public static readonly MediaTopic Spitzer = new("spitzer", "Spitzer exoplanet");
    public static readonly MediaTopic Illustration = new("illustration", "exoplanet illustration");
    public static readonly MediaTopic HabitableZone = new("habitable-zone", "habitable zone exoplanet");

    public static IReadOnlyList<MediaTopic> All { get; } = [Kepler, K2, Tess, Webb, Hubble, Spitzer, Illustration, HabitableZone];

    /// <summary>Topics for a planet, most specific first.</summary>
    public static IReadOnlyList<string> Resolve(string? discoveryFacility, HabitabilityClass habitability)
    {
        var topics = new List<string>(4);
        var f = discoveryFacility ?? "";
        if (f.Contains("K2", StringComparison.OrdinalIgnoreCase)) topics.Add(K2.Key);
        else if (f.Contains("Kepler", StringComparison.OrdinalIgnoreCase)) topics.Add(Kepler.Key);
        if (f.Contains("Transiting Exoplanet Survey", StringComparison.OrdinalIgnoreCase) || f.Contains("TESS", StringComparison.Ordinal)) topics.Add(Tess.Key);
        if (f.Contains("James Webb", StringComparison.OrdinalIgnoreCase) || f.Contains("JWST", StringComparison.OrdinalIgnoreCase)) topics.Add(Webb.Key);
        if (f.Contains("Hubble", StringComparison.OrdinalIgnoreCase)) topics.Add(Hubble.Key);
        if (f.Contains("Spitzer", StringComparison.OrdinalIgnoreCase)) topics.Add(Spitzer.Key);
        if (habitability is HabitabilityClass.High or HabitabilityClass.Moderate) topics.Add(HabitableZone.Key);
        topics.Add(Illustration.Key);
        return topics;
    }
}
