# Spec FPL-002: HomePage

**Status:** Approved (2026-08-01)
**Date:** 2026-08-01

## Problem

F1Portal's root route (`/`) currently renders the drivers list. There is no
front door: nothing tells a visitor what the site is, what is happening in the
sport right now, or where else they can go. The only backend slice that exists
is Drivers (historical, imported from Jolpica-F1); no race, circuit, or
standings data has ever been modelled.

This spec adds a HomePage that answers "what is happening in Formula 1 right
now" at a glance — the season calendar, the next race with its track layout and
session times, the last winners at that circuit, and both championship tables —
and in doing so builds the first race/circuit/standings slices the rest of the
product needs.

**Audience note:** the audience is **F1 enthusiasts generally**, not only the
"deep-history researchers" `PRODUCT.md` originally described. This is what
justifies a current-season homepage in a history-first product. `PRODUCT.md` was
updated on 2026-08-01 to match — Users, Capabilities and Constraints, Evidence
on Hand, and Product Principle 3 all now reflect it.

## Scope

### In

**Backend**

- New domain entities: `Circuit`, `Constructor`, `Race`, `RaceWinner`,
  `DriverStanding`, `ConstructorStanding`, `ImportRun`.
- Full historical import from Jolpica-F1 — **all seasons, 1950–present**
  (verified live: 1172 races, 78 circuits, 1163 race winners), not just the
  current season. Roughly 27 paginated calls at `limit=100`, comfortably within
  Jolpica's rate limits.
- Track layout geometry imported from
  [`bacinger/f1-circuits`](https://github.com/bacinger/f1-circuits) (MIT, 40
  circuits, last updated 2026-02-05), **pinned to a specific commit**, converted
  to normalized SVG path data and stored on `Circuit`. No runtime dependency on
  GitHub.
- Scheduled imports on a **split cadence**, run by a `BackgroundService` +
  `PeriodicTimer`:
  - **On startup** — full history import, but **only when no successful history
    `ImportRun` exists**. Without this a freshly deployed database would serve an
    empty homepage until the first monthly tick.
  - **Monthly** — full history refresh (races, circuits, winners, track layouts).
  - **Daily** — current-season refresh (current season races, winners, driver
    standings, constructor standings).
- **"Current season" is defined as `MAX(Season)` present in `Races`**, not the
  calendar year from `TimeProvider`. In January, before a new calendar is
  published, the year would name a season with no data; the stored maximum always
  names a season that exists, and makes the previous-season standings fallback
  (AC-16) fall out naturally.
- Read endpoints: season calendar, next race, driver standings, constructor
  standings, circuit winners. Separate REST resources, not a UI-shaped aggregate.
- `HybridCache` registration (not currently in `Program.cs` despite being in the
  documented stack) with per-resource TTLs, invalidated when an import completes.

**Frontend**

- `HomePage` at `/`; drivers list moves from `/` to `/drivers`.
- Three-column desktop layout: calendar rail (left), next-race panel (centre),
  standings (right).
- Header navigation with **Tracks** and **Drivers** links.
- All dates and times rendered in the **visitor's local timezone**.

### Out

- **The Tracks page itself.** The header links to it; the route renders a
  placeholder. Building it is a later spec.
- **A race detail page.** Calendar rounds do not navigate to one.
- **Season browsing.** The homepage is current-season only; no year selector.
- **A full standings page.** Both championships are shown in full on the
  homepage; a dedicated page is later work.
- **Authentication.** The site stays public and read-only, consistent with
  `PRODUCT.md`.
- **Publicly triggerable import endpoints** for the new data. Imports are
  scheduled only. (The existing open `POST /api/drivers/import` is left as-is;
  changing it is out of scope here.)
- **Podium / full race results.** Only the race winner is imported and shown.
- **Constructor detail, driver detail changes, or any change to the existing
  Drivers slice** beyond its route moving to `/drivers`.

## Domain Model

| Entity | Key fields | Notes |
|---|---|---|
| `Circuit` | `Id`, `JolpicaCircuitId` (unique), `Name`, `Locality`, `Country`, `Latitude`, `Longitude`, `TrackPath?`, `TrackViewBox?`, `Url?` | `TrackPath` is normalized SVG path data derived from f1-circuits GeoJSON; `null` when the circuit has no match. 78 rows. |
| `Constructor` | `Id`, `JolpicaConstructorId` (unique), `Name`, `Nationality?`, `Url?` | Needed by standings and winners. |
| `Race` | `Id`, `Season`, `Round`, `RaceName`, `CircuitId` (FK), `RaceDateUtc`, `RaceTimeUtc?`, session times (`FirstPractice`, `SecondPractice`, `ThirdPractice`, `Qualifying`, `Sprint`, `SprintQualifying` — each nullable), `Url?` | Unique on (`Season`, `Round`). ~1172 rows. Session times are nullable because historical races have none and sprint weekends differ. |
| `RaceWinner` | `RaceId` (FK, PK), `DriverId` (FK → existing `Driver`), `ConstructorId` (FK), `Grid?`, `Laps?`, `TimeMillis?`, `Status?` | One row per completed race. ~1163 rows; the ~9-race gap against `Race` is exactly the unrun races of the current season. |
| `DriverStanding` | `Id`, `Season`, `Round`, `Position`, `DriverId` (FK), `ConstructorId` (FK), `Points`, `Wins` | Current-season snapshot, replaced on each daily import. |
| `ConstructorStanding` | `Id`, `Season`, `Round`, `Position`, `ConstructorId` (FK), `Points`, `Wins` | As above. |
| `ImportRun` | `Id`, `ImportType`, `StartedAtUtc`, `CompletedAtUtc?`, `Succeeded`, `Error?` | Powers the "as of" freshness timestamp and lets a failed import be distinguished from one that never ran. |

Lifecycle: all data is **derived and idempotently upserted** from Jolpica —
never user-authored, never soft-deleted. A re-import overwrites in place, keyed
on the Jolpica identifiers. Standings rows for a season are replaced wholesale
per import.

The existing `Driver` entity is reused unchanged; `RaceWinner` and
`DriverStanding` hold a real foreign key to it.

**On the VSA boundary:** `CLAUDE.md` states that features must not reference each
other, and these FKs cross from `Features/Races` and `Features/Standings` into
`Features/Drivers`. This is a deliberate, confirmed exception: EF entities are
treated as a **shared kernel**, following precedent already set by
`AppDbContext`, which imports `Features.Drivers` today and is therefore already
an accepted cross-feature integration point. Handlers still never call into
another feature's handlers — only the entity graph is shared.

## API Contract

All endpoints are anonymous `GET`s under `/api`, following the existing
`IEndpointGroup` + Mediator conventions in `Features/Drivers/`.

| Verb | Route | Request | Response | Errors |
|---|---|---|---|---|
| GET | `/api/races` | `season` (int, optional — defaults to current season) | `{ season, races: [{ round, raceName, circuitId, circuitName, country, locality, raceDateUtc, raceTimeUtc, state }], asOf }` where `state` ∈ `completed \| next \| upcoming` | 400 on invalid season |
| GET | `/api/races/next` | — | `{ isFallback, race: { season, round, raceName, circuit: { circuitId, name, locality, country, latitude, longitude, trackPath, trackViewBox }, raceDateUtc, raceTimeUtc, sessions: [{ name, startUtc }] }, winner?, asOf }` | 404 only if no races exist at all |
| GET | `/api/standings/drivers` | `season` (optional) | `{ season, round, standings: [{ position, driverId, code, givenName, familyName, constructorName, points, wins }], isPreviousSeason, asOf }` | 400 on invalid season |
| GET | `/api/standings/constructors` | `season` (optional) | `{ season, round, standings: [{ position, constructorId, name, nationality, points, wins }], isPreviousSeason, asOf }` | 400 on invalid season |
| GET | `/api/circuits/{circuitId}/winners` | `take` (int, default 5, max 25) | `{ circuitId, circuitName, totalRaces, winners: [{ season, round, raceName, raceDate, driverId, givenName, familyName, constructorName }] }` | 404 if circuit unknown |

Notes:

- `/api/races/next` encapsulates the "which race is next" rule (below) and the
  season-over fallback, so the client never computes it. `isFallback: true`
  means the panel is showing the **most recent completed race** rather than an
  upcoming one; `winner` is populated only in that case.
- `winners` is returned **most recent first**, unlike Jolpica's oldest-first
  ordering.
- All timestamps are UTC ISO-8601. Conversion to local time is the client's job.
- `asOf` is the `CompletedAtUtc` of the last successful import that fed the
  resource.

## Authorization

None. Every endpoint is anonymous, matching the existing public read-only
posture. No import endpoint is exposed for the new data — imports run only on
the in-process schedule, so there is no HTTP surface to abuse against Jolpica's
free API.

## Edge Cases & Failure Modes

| Case | Behavior |
|---|---|
| **Race weekend in progress** | The in-progress weekend stays "next" through Sunday. A race counts as finished once `RaceTimeUtc + 3h` has passed (see Deferred Decisions); only then does the panel advance to the following round. |
| **Season finished / next calendar not yet published** | `/api/races/next` returns the **most recent completed race** with `isFallback: true`, and the panel renders as "Last race" with its winner. The centerpiece is never empty. |
| **Standings requested before round 1 of a season** | Fall back to the **final standings of the previous season**, with `isPreviousSeason: true` so the UI can label it. |
| **Circuit has no f1-circuits GeoJSON match** | `trackPath` is `null`. The panel renders a **minimal inline SVG locator** built from the circuit's latitude/longitude — no tile provider, no mapping library, no external request. Panel shape stays consistent. |
| **Circuit has fewer than 5 past winners** | Return what exists. Zero winners renders an explicit "first race at this circuit" state rather than an empty table or padded rows. |
| **Scheduled import fails or has never run** | Endpoints always serve whatever is in Postgres. The UI shows an "as of <date>" line sourced from `ImportRun`, so stale data is visibly stale rather than silently wrong. A failed import never leaves partial data visible — each import commits per page and records success separately. |
| **Jolpica unavailable during import** | The import fails, is logged, records `Succeeded = false` on `ImportRun`, and is retried on the next tick. Existing data is left untouched. The standard resilience handler already configured on `JolpicaClient` covers transient faults. |
| **Race with no published `time`** | Historical races and some calendar entries have a date but no time. Treated as finished if the date is in the past; session list omits missing sessions entirely. |
| **Overlapping import runs** | The `BackgroundService` runs imports sequentially and skips a tick if the previous run is still in progress. |
| **Empty database on a fresh deploy** | The history import runs at startup when no successful history `ImportRun` exists, so the homepage has data without waiting for the monthly tick. On subsequent startups it is skipped. |

## Non-Functional Requirements

- **Data volume:** ~1172 races, 78 circuits, ~1163 winners, ~22 driver +
  10 constructor standings rows per season. Trivial for Postgres; no pagination
  needed on any homepage endpoint except `winners` (capped at 25).
- **Import cost:** ~27 Jolpica calls for a full history refresh, ~4 for the
  daily current-season refresh. Well inside rate limits.
- **Caching:** `HybridCache` with per-resource TTLs — calendar ~6h, circuit
  winners ~24h, standings ~15min, next race ~15min. All homepage cache entries
  are evicted when the corresponding import completes.
- **Latency:** homepage endpoints p95 < 200ms served warm from cache, < 500ms
  cold from Postgres.
- **First paint:** the homepage issues its endpoint calls in parallel; no panel
  blocks another. Each panel has its own loading and error state.
- **Coverage:** the repository's CI gate requires **85% branch coverage** on
  `F1Portal.Api` (spec F1H-001). New slices must be tested to clear it.
- **Testing is part of the deliverable, not a follow-up.** Every acceptance
  criterion below maps to at least one test, named after it (`AC-9` →
  `NextRace_DuringRaceWeekend_ReturnsCurrentWeekend`). Backend slices get
  integration tests via `ApiFixture` (WebApplicationFactory +
  Testcontainers.PostgreSql), following the existing
  `tests/F1Portal.Tests/Features/Drivers/` structure. Jolpica and f1-circuits are
  stubbed at the `HttpClient` layer using the established `FakeJolpicaHandler`
  pattern — no test may hit a live third-party API. A slice is not done until its
  tests pass.
- **Responsive:** three columns on desktop; on narrow viewports the panels stack
  **next race → standings → calendar**.

## Integrations

| Source | Used for | Terms |
|---|---|---|
| **Jolpica-F1** (`https://api.jolpi.ca/ergast/f1/`) | Calendar, sessions, standings, winners, circuits | Already integrated via `JolpicaClient`. Free community successor to Ergast; rate limited. New endpoints needed: `/{season}/races.json`, `/{season}/driverStandings.json`, `/{season}/constructorStandings.json`, `/circuits.json`, `/results/1.json`, `/circuits/{id}/results/1.json` |
| **bacinger/f1-circuits** (GitHub raw) | Track layout geometry | **MIT licensed.** Fetched at import time from a pinned commit, converted to SVG path data, stored in Postgres. Not called at request time |

The f1-circuits repository uses its own circuit identifiers (`nl-1948`,
`ae-2009`) rather than Jolpica's (`zandvoort`, `yas_marina`), so a
hand-maintained mapping table is required. Only 40 outlines exist against 78
historical circuits; every circuit on the current calendar must be verified as
mapped during implementation, and any unmatched circuit falls back to the SVG
locator. (`zandvoort` → `nl-1948` is verified; the rest are not.)

No events are published, no webhooks, no outbound side effects.

## Acceptance Criteria

**Calendar**

- **AC-1** — Given the current season has 23 rounds, when a visitor opens `/`,
  then the calendar rail lists all 23 rounds in round order with round number,
  race name, and local-time date.
- **AC-2** — Given rounds 1–11 are complete and round 12 is next, when the
  calendar renders, then rounds 1–11 show a `completed` state, round 12 shows a
  `next` state, and rounds 13–23 show an `upcoming` state.
- **AC-3** — Given the calendar has more rounds than fit the viewport, when the
  page loads, then the rail is scrolled so the next round is in view.
- **AC-4** — Given a completed round, when the visitor activates it, then it
  expands in place to show that race's winner and constructor. Upcoming rounds
  are not activatable and expose no link.

**Next race**

- **AC-5** — Given the next race is round 12 at Zandvoort, when the homepage
  renders, then the centre panel shows the race name, round number, circuit name
  with locality and country, and the race date/time in the visitor's local
  timezone.
- **AC-6** — Given the next race's circuit has track geometry, when the panel
  renders, then the track outline is drawn as an inline SVG from stored path
  data, with no request to any third party.
- **AC-7** — Given a circuit with no track geometry, when the panel renders,
  then a coordinate-based SVG locator is shown in place of the outline and the
  panel keeps the same dimensions.
- **AC-8** — Given a sprint weekend, when the panel renders, then every session
  present in the data (practice, sprint qualifying, sprint, qualifying) is listed
  with its local start time, and absent sessions are omitted rather than shown
  empty.
- **AC-9** — Given the current time is between a race weekend's first session
  and 3 hours after that race's start, when the homepage renders, then that
  weekend's race — not the following round — is shown as next.
- **AC-10** — Given more than 3 hours have passed since the final round's start
  and no next season calendar exists, when the homepage renders, then the panel
  shows the most recent completed race labelled as the last race, including its
  winner.

**Circuit winners**

- **AC-11** — Given the next race is at a circuit with 35 recorded winners, when
  the panel renders, then the 5 **most recent** winners are listed newest-first
  with season, driver, and constructor.
- **AC-12** — Given a circuit with 2 recorded winners, when the panel renders,
  then exactly 2 rows are shown with no padding.
- **AC-13** — Given a circuit that has never hosted a race, when the panel
  renders, then a "first race at this circuit" state is shown instead of an empty
  table.

**Standings**

- **AC-14** — Given the current season is under way, when the homepage renders,
  then the standings panel shows the complete driver standings — position, driver
  code, constructor, points, wins — for every driver, defaulting to the Drivers
  tab.
- **AC-15** — Given the visitor selects the Constructors tab, when it activates,
  then the complete constructor standings are shown with position, constructor,
  points, and wins, without a full page reload.
- **AC-16** — Given a season has started but no race has run, when the standings
  render, then the previous season's final standings are shown, explicitly
  labelled as such.

**Freshness and failure**

- **AC-17** — Given the last successful standings import completed on a given
  date, when the standings panel renders, then an "as of <date>" indicator shows
  that date in the visitor's local timezone.
- **AC-18** — Given the scheduled import has failed for several days, when the
  homepage renders, then the page still renders fully from stored data and the
  "as of" indicator reflects the last successful import, not the attempt.
- **AC-19** — Given one endpoint fails, when the homepage renders, then the other
  panels still render and only the failing panel shows an error state.

**Imports**

- **AC-20** — Given an empty database, when the full history import runs, then
  all circuits, races, and race winners from 1950 to the current season are
  persisted, and re-running it inserts no duplicates.
- **AC-21** — Given the full import runs, when it processes circuits, then every
  circuit with an f1-circuits match has non-null track path data and every
  unmatched circuit has null, with unmatched circuits logged.
- **AC-22** — Given a scheduled import completes successfully, when it finishes,
  then an `ImportRun` row records completion and the affected cache entries are
  evicted.
- **AC-23** — Given Jolpica is unreachable, when a scheduled import runs, then
  the failure is logged, `ImportRun` records it as failed, previously stored data
  is unchanged, and the next tick retries.
- **AC-27** — Given a database with no successful history `ImportRun`, when the
  application starts, then the full history import runs immediately; and given a
  database that already has one, when the application starts, then it is skipped.

**Navigation and routing**

- **AC-24** — Given a visitor is anywhere on the site, when they use the header,
  then Tracks and Drivers links are present; Drivers navigates to `/drivers` and
  Tracks navigates to a placeholder route.
- **AC-25** — Given a visitor opens `/`, then the HomePage renders; given they
  open `/drivers`, then the existing drivers list renders unchanged.
- **AC-26** — Given a viewport narrower than the three-column breakpoint, when
  the homepage renders, then panels stack in the order next race, standings,
  calendar, and no horizontal scrolling occurs.

## Deferred Decisions

| Decision | Chosen fallback | Revisit trigger |
|---|---|---|
| When exactly a race counts as "finished" | Race start + **3 hours** | If the panel is observed advancing during a red-flagged or delayed race |
| Whether the calendar shows each completed round's winner inline rather than on expand | Winner shown **on expand only** | If the rail feels information-poor once built |
| Podium (top 3) instead of winner only | **Winner only** — only `position=1` results are imported | When a race detail page is specced, which will need full results anyway |
| Exact HybridCache TTL values | Calendar 6h, winners 24h, standings 15min, next race 15min | If observed staleness or database load says otherwise |
| Whether `POST /api/drivers/import` should also be closed or protected | Left **open and unchanged** | When auth lands, or if abuse is observed |
| Season browsing (year selector on the calendar) | **Not in v1** — current season only | When the Tracks page or a history-browsing spec is written |
| ~~Updating `PRODUCT.md` to the widened audience~~ | **Done 2026-08-01** — no longer deferred | — |

## Open Questions

None.

## Amendments

**2026-08-01 — post-approval, raised during `/plan`, decided by the developer.**
Three gaps found while mapping acceptance criteria to implementation steps:

1. **First-run bootstrap was missing.** The spec scheduled the history import
   monthly but said nothing about a fresh deploy, which would have served an
   empty homepage until the first tick. Added: history import runs at startup
   when no successful history `ImportRun` exists (new AC-27).
2. **"Current season" was never defined.** Added: `MAX(Season)` from `Races`,
   not the `TimeProvider` calendar year.
3. **The `Driver` foreign key crosses a VSA feature boundary** that `CLAUDE.md`
   forbids. Recorded as a deliberate shared-kernel exception rather than left
   implicit.

Status remains **Approved** — each change is a decision the developer made
explicitly rather than a reinterpretation of the spec.

---

**Related:** F1H-001 (CI pipeline — the 85% branch coverage gate applies to all
slices added here).
