using F1Portal.Api.Common.Integrations.OpenF1;

namespace F1Portal.Tests.Features.DataImport;

/// <summary>
/// OpenF1 and Jolpica name the same teams differently, so matching them is where team
/// colours would silently go missing. Pure logic — runs without a database.
/// </summary>
public sealed class TeamNameMatcherTests
{
    /// <summary>
    /// Built exactly as the importer builds it: every key is the *normalized* form of a
    /// constructor's name or id, so underscores are already stripped. An earlier version of
    /// this fixture also seeded raw ids like "red_bull", which production never produces —
    /// that hid a bug where an override target was compared against normalized keys and
    /// every underscored id silently failed to match.
    /// </summary>
    private static readonly Dictionary<string, string> Constructors = BuildLookup(
        [
            ("mercedes", "Mercedes"),
            ("ferrari", "Ferrari"),
            ("mclaren", "McLaren"),
            ("red_bull", "Red Bull"),
            ("rb", "RB F1 Team"),
            ("alpine", "Alpine F1 Team"),
            ("haas", "Haas F1 Team"),
            ("aston_martin", "Aston Martin"),
            ("williams", "Williams"),
            ("audi", "Audi"),
        ]);

    private static Dictionary<string, string> BuildLookup((string Id, string Name)[] constructors)
    {
        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (id, name) in constructors)
        {
            lookup[TeamNameMatcher.Normalize(name)] = id;
            lookup[TeamNameMatcher.Normalize(id)] = id;
        }

        return lookup;
    }

    [Theory]
    [InlineData("Mercedes", "mercedes")]
    [InlineData("Ferrari", "ferrari")]
    [InlineData("McLaren", "mclaren")]
    [InlineData("Williams", "williams")]
    [InlineData("Audi", "audi")]
    [InlineData("Aston Martin", "aston_martin")]
    public void Resolve_MatchesTeamsWhoseNamesAgree(string openF1Name, string expected)
    {
        Assert.Equal(expected, TeamNameMatcher.Resolve(openF1Name, Constructors));
    }

    [Theory]
    // The pairs normalising alone cannot solve: OpenF1's marketing names versus Jolpica's.
    [InlineData("Red Bull Racing", "red_bull")]
    [InlineData("Racing Bulls", "rb")]
    [InlineData("Haas F1 Team", "haas")]
    [InlineData("Alpine", "alpine")]
    public void Resolve_MatchesTeamsWhoseNamesDiffer(string openF1Name, string expected)
    {
        Assert.Equal(expected, TeamNameMatcher.Resolve(openF1Name, Constructors));
    }

    [Fact]
    public void Resolve_ReturnsNull_ForATeamJolpicaDoesNotKnowYet()
    {
        // A team OpenF1 lists before Jolpica does must not be forced onto a wrong constructor.
        Assert.Null(TeamNameMatcher.Resolve("Brand New Racing", Constructors));
    }

    [Fact]
    public void Resolve_IgnoresCaseSpacingAndPunctuation()
    {
        Assert.Equal("astonmartin", TeamNameMatcher.Normalize("Aston-Martin "));
        Assert.Equal("aston_martin", TeamNameMatcher.Resolve("ASTON MARTIN", Constructors));
    }

    [Fact]
    public void Normalize_StripsEverythingButLettersAndDigits()
    {
        Assert.Equal("rbf1team", TeamNameMatcher.Normalize("RB F1 Team"));
        Assert.Equal("redbullracing", TeamNameMatcher.Normalize("Red Bull Racing"));
    }
}
