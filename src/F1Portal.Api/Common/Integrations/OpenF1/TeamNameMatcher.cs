namespace F1Portal.Api.Common.Integrations.OpenF1;

/// <summary>
/// Resolves an OpenF1 team name to a Jolpica constructor id.
/// </summary>
/// <remarks>
/// The two sources name the same teams differently — OpenF1 says "Red Bull Racing" and
/// "Racing Bulls" where Jolpica says "red_bull" and "rb" — so normalising the strings is not
/// enough on its own. The explicit entries cover only the pairs where normalising fails;
/// everything else falls through to a normalised comparison, which keeps this from becoming
/// a table that must be edited whenever a team is renamed.
/// </remarks>
public static class TeamNameMatcher
{
    private static readonly Dictionary<string, string> Overrides = new(StringComparer.OrdinalIgnoreCase)
    {
        ["redbullracing"] = "red_bull",
        ["racingbulls"] = "rb",
        ["rbf1team"] = "rb",
        ["haasf1team"] = "haas",
        ["alpinef1team"] = "alpine",
        ["cadillacf1team"] = "cadillac",
        ["kicksauber"] = "sauber",
        ["stakef1team"] = "sauber",
    };

    /// <summary>Lowercases and strips everything that is not a letter or digit.</summary>
    public static string Normalize(string value) =>
        string.Concat(value.Where(char.IsLetterOrDigit)).ToLowerInvariant();

    /// <summary>
    /// Finds the constructor id whose id or name matches <paramref name="openF1TeamName"/>,
    /// or null when the team cannot be resolved — a new team OpenF1 knows before Jolpica does.
    /// </summary>
    public static string? Resolve(
        string openF1TeamName,
        IReadOnlyDictionary<string, string> constructorIdsByNormalizedName)
    {
        var normalized = Normalize(openF1TeamName);

        // The override targets are constructor ids, but the lookup is keyed by normalized
        // text — so the target must be normalized too, or an id containing an underscore
        // ("red_bull" -> "redbull") never matches its own entry.
        if (Overrides.TryGetValue(normalized, out var mapped)
            && constructorIdsByNormalizedName.TryGetValue(Normalize(mapped), out var viaOverride))
        {
            return viaOverride;
        }

        return constructorIdsByNormalizedName.TryGetValue(normalized, out var direct) ? direct : null;
    }
}
