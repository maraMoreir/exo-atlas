namespace ExoAtlas.Domain.Habitability;

public sealed record HabitabilityInputs(
    double? EquilibriumTempK,
    double? InsolationEarth,
    double? SemiMajorAxisAu,
    double? StellarLuminositySun,
    double? RadiusEarth,
    double? MassEarth);
