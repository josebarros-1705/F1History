using System.Net;
using System.Net.Http.Json;

namespace F1Portal.Tests.Fixtures;

/// <summary>
/// Stands in for Jolpica-F1 across races, circuits, results and standings. No test may reach
/// the live API — it is a rate-limited free service.
/// </summary>
public sealed class FakeJolpicaApiHandler : HttpMessageHandler
{
    public const int Season = 2026;

    /// <summary>When set, every request fails — used to assert import failure handling.</summary>
    public bool ThrowOnEveryRequest { get; set; }

    /// <summary>
    /// Serves a multi-page dataset where a full page of result rows collapses into fewer
    /// races, as a 1950s shared drive does. Reproduces the pagination bug where the loop
    /// compared race count against the page size and stopped after one page.
    /// </summary>
    public bool LargeWinnerDataset { get; set; }

    public const int LargeTotalResults = 150;
    public const int LargeFirstPageRaces = 97;

    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;

        if (ThrowOnEveryRequest)
        {
            throw new HttpRequestException("Jolpica is unreachable");
        }

        var path = request.RequestUri!.AbsolutePath;
        var offset = ParseOffset(request.RequestUri);

        object payload = path switch
        {
            var p when p.Contains("circuits.json") => Circuits(),
            var p when p.Contains("driverStandings") => DriverStandings(),
            var p when p.Contains("constructorStandings") => ConstructorStandings(),
            var p when p.Contains("results/1.json") => LargeWinnerDataset ? LargeWinners(offset) : Winners(),
            _ => LargeWinnerDataset ? LargeRaces(offset) : Races(),
        };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload),
        });
    }

    private static int ParseOffset(Uri uri)
    {
        var query = uri.Query.TrimStart('?').Split('&');
        var pair = query.FirstOrDefault(part => part.StartsWith("offset=", StringComparison.Ordinal));

        return pair is null ? 0 : int.Parse(pair["offset=".Length..]);
    }

    /// <summary>All rounds of one season, enough to span more than a single page.</summary>
    private static object LargeRaces(int offset)
    {
        var rounds = Enumerable.Range(offset + 1, Math.Max(0, Math.Min(100, LargeTotalResults - offset)))
            .Select(round => (object)new
            {
                season = "1955",
                round = round.ToString(),
                raceName = $"Race {round}",
                url = (string?)null,
                date = "1955-05-22",
                time = (string?)null,
                Circuit = new { circuitId = "zandvoort", circuitName = "Circuit Park Zandvoort", url = (string?)null, Location = (object?)null },
            })
            .ToArray();

        return new { MRData = new { total = LargeTotalResults.ToString(), RaceTable = new { Races = rounds } } };
    }

    /// <summary>
    /// Page one returns fewer races than result rows requested — the shared-drive case.
    /// </summary>
    private static object LargeWinners(int offset)
    {
        // Page one carries 100 result rows but only 97 races (three shared drives); page two
        // resumes at the next unserved race so the two pages together cover every round.
        var (start, count) = offset == 0
            ? (1, LargeFirstPageRaces)
            : (LargeFirstPageRaces + 1, LargeTotalResults - LargeFirstPageRaces);

        var races = Enumerable.Range(start, Math.Max(0, count))
            .Select(round => (object)new
            {
                season = "1955",
                round = round.ToString(),
                raceName = $"Race {round}",
                date = "1955-05-22",
                time = (string?)null,
                Circuit = new { circuitId = "zandvoort", circuitName = "Circuit Park Zandvoort", url = (string?)null, Location = (object?)null },
                Results = new object[]
                {
                    new
                    {
                        position = "1",
                        grid = "1",
                        laps = "60",
                        status = "Finished",
                        Driver = new
                        {
                            driverId = $"driver_{round}",
                            givenName = "Given",
                            familyName = $"Family{round}",
                            code = (string?)null,
                            permanentNumber = (string?)null,
                            dateOfBirth = (string?)null,
                            nationality = "Testlandia",
                            url = (string?)null,
                        },
                        Constructor = new { constructorId = "ferrari", name = "Ferrari", nationality = "Italian", url = (string?)null },
                        Time = (object?)null,
                    },
                },
            })
            .ToArray();

        return new { MRData = new { total = LargeTotalResults.ToString(), RaceTable = new { Races = races } } };
    }

    private static object Circuits() => new
    {
        MRData = new
        {
            total = "2",
            CircuitTable = new
            {
                Circuits = new object[]
                {
                    new
                    {
                        circuitId = "zandvoort",
                        circuitName = "Circuit Park Zandvoort",
                        url = "https://example.test/zandvoort",
                        Location = new { lat = "52.3888", @long = "4.54092", locality = "Zandvoort", country = "Netherlands" },
                    },
                    new
                    {
                        circuitId = "nowhere",
                        circuitName = "Circuit of Nowhere",
                        url = (string?)null,
                        // Deliberately far from every f1-circuits entry, so it exercises the
                        // unmatched-circuit path that leaves TrackPath null.
                        Location = new { lat = "0.0", @long = "0.0", locality = "Null Island", country = "Nowhere" },
                    },
                },
            },
        },
    };

    private static object Races() => new
    {
        MRData = new
        {
            total = "2",
            RaceTable = new
            {
                Races = new object[]
                {
                    new
                    {
                        season = Season.ToString(),
                        round = "1",
                        raceName = "Dutch Grand Prix",
                        url = "https://example.test/dutch",
                        date = "2026-08-23",
                        time = "13:00:00Z",
                        Circuit = new { circuitId = "zandvoort", circuitName = "Circuit Park Zandvoort", url = (string?)null, Location = (object?)null },
                        FirstPractice = new { date = "2026-08-21", time = "10:30:00Z" },
                        Qualifying = new { date = "2026-08-22", time = "14:00:00Z" },
                        Sprint = new { date = "2026-08-22", time = "10:00:00Z" },
                    },
                    new
                    {
                        season = Season.ToString(),
                        round = "2",
                        raceName = "Nowhere Grand Prix",
                        url = (string?)null,
                        date = "2026-09-06",
                        // No time published: exercises the null RaceStartUtc path.
                        time = (string?)null,
                        Circuit = new { circuitId = "nowhere", circuitName = "Circuit of Nowhere", url = (string?)null, Location = (object?)null },
                    },
                },
            },
        },
    };

    private static object Winners() => new
    {
        MRData = new
        {
            total = "1",
            RaceTable = new
            {
                Races = new object[]
                {
                    new
                    {
                        season = Season.ToString(),
                        round = "1",
                        raceName = "Dutch Grand Prix",
                        date = "2026-08-23",
                        time = "13:00:00Z",
                        Circuit = new { circuitId = "zandvoort", circuitName = "Circuit Park Zandvoort", url = (string?)null, Location = (object?)null },
                        Results = new object[]
                        {
                            new
                            {
                                position = "1",
                                grid = "2",
                                laps = "72",
                                status = "Finished",
                                Driver = new
                                {
                                    driverId = "antonelli",
                                    givenName = "Andrea Kimi",
                                    familyName = "Antonelli",
                                    code = "ANT",
                                    permanentNumber = "12",
                                    dateOfBirth = "2006-08-25",
                                    nationality = "Italian",
                                    url = (string?)null,
                                },
                                Constructor = new { constructorId = "mercedes", name = "Mercedes", nationality = "German", url = (string?)null },
                                Time = new { millis = "5400000", time = "1:30:00.000" },
                            },
                        },
                    },
                },
            },
        },
    };

    private static object DriverStandings() => new
    {
        MRData = new
        {
            total = "2",
            StandingsTable = new
            {
                StandingsLists = new object[]
                {
                    new
                    {
                        season = Season.ToString(),
                        round = "11",
                        DriverStandings = new object[]
                        {
                            new
                            {
                                position = "1",
                                points = "219",
                                wins = "6",
                                Driver = new
                                {
                                    driverId = "antonelli",
                                    givenName = "Andrea Kimi",
                                    familyName = "Antonelli",
                                    code = "ANT",
                                    permanentNumber = "12",
                                    dateOfBirth = "2006-08-25",
                                    nationality = "Italian",
                                    url = (string?)null,
                                },
                                Constructors = new object[]
                                {
                                    new { constructorId = "mercedes", name = "Mercedes", nationality = "German", url = (string?)null },
                                },
                            },
                            new
                            {
                                position = "2",
                                // Half points have been awarded in shortened races.
                                points = "169.5",
                                wins = "1",
                                Driver = new
                                {
                                    driverId = "hamilton",
                                    givenName = "Lewis",
                                    familyName = "Hamilton",
                                    code = "HAM",
                                    permanentNumber = "44",
                                    dateOfBirth = "1985-01-07",
                                    nationality = "British",
                                    url = (string?)null,
                                },
                                Constructors = new object[]
                                {
                                    new { constructorId = "ferrari", name = "Ferrari", nationality = "Italian", url = (string?)null },
                                },
                            },
                        },
                    },
                },
            },
        },
    };

    private static object ConstructorStandings() => new
    {
        MRData = new
        {
            total = "1",
            StandingsTable = new
            {
                StandingsLists = new object[]
                {
                    new
                    {
                        season = Season.ToString(),
                        round = "11",
                        ConstructorStandings = new object[]
                        {
                            new
                            {
                                position = "1",
                                points = "400",
                                wins = "7",
                                Constructor = new { constructorId = "mercedes", name = "Mercedes", nationality = "German", url = (string?)null },
                            },
                        },
                    },
                },
            },
        },
    };
}
