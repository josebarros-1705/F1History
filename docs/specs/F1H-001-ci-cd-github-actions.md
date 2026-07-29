# Spec F1H-001: CI/CD Pipeline with GitHub Actions

**Status:** Approved (2026-07-29)
**Date:** 2026-07-29

## Problem

There is currently no automated verification that the solution builds or that
tests pass before code lands on `main`. This spec adds a minimal CI pipeline
that catches build breaks and test failures automatically, and blocks merging
when they occur. This is the first iteration — later work will likely extend
it (lint, Docker publish, deploy), but that is explicitly out of scope here.

## Scope

### In

- A GitHub Actions workflow with two separate jobs: `build` and `test`.
- Triggers on push to `main` and on pull requests targeting `main`. (Originally
  "push on any branch" — changed after the first real PR run showed every
  commit on a branch with an open PR triggering the workflow twice, once per
  trigger. Restricting `push` to `main` means every commit is still checked
  exactly once: direct pushes to `main` via `push`, everything else via the
  PR's `pull_request` trigger.)
- Runner: `ubuntu-latest`.
- `build` job: restore + build the solution, failing the job on any build error.
- `test` job: restore + run all tests in `F1History.Tests`, collecting branch
  coverage via `Microsoft.Testing.Extensions.CodeCoverage` (`dotnet test
  --coverage --coverage-output-format cobertura`) — **not** `coverlet.collector`
  as originally specced; this project's test runner is Microsoft.Testing.Platform
  (set via `global.json`), which does not support VSTest-based collectors like
  `coverlet.collector` at all (`dotnet test` refuses `--collect`/`--settings`
  outright). Discovered during implementation; see Deferred Decisions.
- Branch coverage threshold of **85%**, measured against `F1History.Api` only
  (test project code excluded from the measurement). The `test` job fails if
  coverage falls below this threshold.
- A `ReportGenerator` step that reads the Cobertura output and enforces the
  85% branch-coverage threshold, since the coverage collector only produces a
  report and does not fail the build on its own.
- Branch coverage percentage published to the GitHub Actions job summary
  (`$GITHUB_STEP_SUMMARY`) on every run, pass or fail.
- `concurrency` group configured so a new push to the same branch/PR cancels
  any in-progress run for that ref.
- Required status checks configured on `main` for both the `build` and `test`
  jobs. **"Include administrators" starts OFF** — see Deferred Decisions for
  why and the trigger to turn it on.

### Out

- `dotnet format --verify-no-changes` (style/formatting check).
- Docker image build/publish — no registry or deploy target exists yet.
- NuGet vulnerability scanning (`dotnet list package --vulnerable`).
- Any deployment step.
- Line coverage reporting — only branch coverage is shown/enforced.

## Domain Model

N/A — this is CI infrastructure, not a data feature.

## API Contract

N/A — no HTTP endpoints are introduced.

## Authorization

- Required status checks on `main` are configured for `build` and `test`.
  **"Include administrators" starts OFF**: the repo currently has zero real
  test coverage of `F1History.Api` (only the template's placeholder test
  exists), so a hard 85%-branch-coverage gate that even the owner can't
  bypass would block every merge, including the first real feature PR. Once
  real coverage exists, flip this on (see Deferred Decisions).
- No restriction on who can trigger the workflow beyond GitHub's defaults for
  this (currently private/solo) repository.

## Edge Cases & Failure Modes

- **Build fails** → `build` job fails → pipeline reports failure → PR blocked.
- **Any test fails** → `test` job fails → pipeline reports failure → PR blocked.
- **Branch coverage < 85%** → the `ReportGenerator` threshold-check step fails
  → `test` job fails → PR blocked. Coverage % still appears in the job summary
  even on failure.
- **New commit pushed to a branch/PR with a run already in progress** → the
  existing run for that ref is cancelled via a `concurrency` group; only the
  latest commit's run completes.
- **`build` and `test` run as separate jobs** (confirmed choice over sharing
  build artifacts): the `test` job independently restores and builds from a
  clean checkout. This duplicates some restore/build work versus artifact
  sharing, accepted for simplicity on this small, solo-maintained project.

## Non-Functional Requirements

- Runner: `ubuntu-latest`.
- No specific duration/latency budget requested; default GitHub Actions job
  timeout applies.
- NuGet restore should use dependency caching to keep the duplicated
  restore/build in the `test` job fast (implementation detail for `/plan`).

## Integrations

- GitHub Actions job summary (`$GITHUB_STEP_SUMMARY`) — coverage report
  destination.
- GitHub branch protection / required status checks API — configured as part
  of this work (a real, live change to this repository's settings, not just
  documentation).

## Acceptance Criteria

- **AC-1:** Pushing directly to `main`, or opening/updating a PR targeting
  `main`, triggers the workflow with both the `build` and `test` jobs.
- **AC-2:** Given the solution does not compile, when the `build` job runs,
  then it fails and the overall workflow reports failure.
- **AC-3:** Given any test in `F1History.Tests` fails, when the `test` job
  runs, then it fails and the overall workflow reports failure.
- **AC-4:** Given branch coverage of `F1History.Api` is below 85%, when the
  `test` job's coverage-threshold step runs, then it fails and the overall
  workflow reports failure.
- **AC-5:** Given the `test` job runs (pass or fail), then the branch coverage
  percentage is visible in the GitHub Actions job summary for that run.
- **AC-6:** Given a PR targeting `main` where `build` or `test` has failed,
  when a non-admin attempts to merge, then GitHub blocks the merge until both
  checks pass. (Admins can currently bypass — see Deferred Decisions; this
  criterion tightens to include admins once `enforce_admins` is turned on.)
- **AC-7:** Given a run is in progress for a branch/PR and a new commit is
  pushed to the same ref, when the new run starts, then the previous
  in-progress run for that ref is cancelled.

## Deferred Decisions

- **Coverage tooling: `Microsoft.Testing.Extensions.CodeCoverage`, not
  `coverlet.collector`** — resolved during implementation.
  `coverlet.collector` is a VSTest data collector; this project's test runner
  is Microsoft.Testing.Platform (MTP), which `dotnet test` enforces exclusively
  once `global.json` opts in (`"test": {"runner": "Microsoft.Testing.Platform"}`)
  — VSTest flags (`--collect`, `--settings`) are rejected outright. The
  MTP-native equivalent, `Microsoft.Testing.Extensions.CodeCoverage`, produces
  the same Cobertura format via `dotnet test --coverage
  --coverage-output-format cobertura`, so the `ReportGenerator` threshold step
  downstream is unaffected. Exclusion of `F1History.Tests` from the
  measurement uses this package's own config rather than a VSTest
  `.runsettings` file.
- **`enforce_admins` starts `false`** — fallback: the repo owner can bypass
  the required checks (including the 85% coverage gate) until real feature
  code in `F1History.Api` has test coverage. **Revisit trigger:** once the
  first real feature (non-template) code is covered ≥85% and a normal PR has
  merged cleanly through the gate, flip `enforce_admins` to `true` via `gh api`
  so AC-6 applies to everyone.
- **NuGet caching strategy for the `test` job's independent restore** —
  fallback: use `actions/setup-dotnet`'s built-in cache support or
  `actions/cache` keyed on `Directory.Packages.props`/`*.csproj` hashes;
  exact choice left to implementation.
- **.NET SDK version pinning** — resolved during implementation: `global.json`
  had no `sdk` key at all (only a `test.runner` key), so one was added
  (`10.0.110`, `rollForward: latestFeature`) and the workflow reads from it via
  `actions/setup-dotnet`'s `global-json-file` input.

## Open Questions

None.
