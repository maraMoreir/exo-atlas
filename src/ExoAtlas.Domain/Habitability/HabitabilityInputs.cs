namespace ExoAtlas.Domain.Habitability;

/// <summary>Normalized measurements needed by the habitability heuristic. Every field may be missing.</summary>
public sealed record HabitabilityInputs(
    double? EquilibriumTempK,
    double? InsolationEarth,
    double? SemiMajorAxisAu,
    double? StellarLuminositySun,
    double? RadiusEarth,
    double? MassEarth);
