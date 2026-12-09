namespace ExoAtlas.Domain.Habitability;

public enum HabitabilityClass
{
    InsufficientData = 0,
    Low = 1,
    Moderate = 2,
    High = 3,
}

public static class HabitabilityClassExtensions
{
    extension(HabitabilityClass value)
    {
        /// <summary>Human-readable label; missing critical variables are reported as "Insufficient Data".</summary>
        public string Label => value switch
        {
            HabitabilityClass.InsufficientData => "Insufficient Data",
            _ => value.ToString(),
        };
    }

    public static bool TryParseLoose(string? text, out HabitabilityClass value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var compact = text.Replace(" ", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
        return Enum.TryParse(compact, ignoreCase: true, out value) && Enum.IsDefined(value);
    }
}
