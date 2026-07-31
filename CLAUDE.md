# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Context

F1Portal is a .NET 10 REST API serving historical and current Formula 1 data (races, drivers, standings, results, championships). CRUD-heavy domain, solo developer, single deployable — architecture favors low ceremony over layering.

## Tech Stack

- **.NET 10** / C# 14
- **ASP.NET Core Minimal APIs** — `IEndpointGroup` per feature with `app.MapEndpoints()` auto-discovery
- **Entity Framework Core** with **Npgsql** (PostgreSQL)
- **Mediator** (source-generated, MIT) — command/query dispatch
- **FluentValidation** — request validation
- **JWT Bearer** — authentication
- **HybridCache** — in-process + distributed caching
- **xUnit v3** + **Testcontainers.PostgreSql** — testing

## Architecture: Vertical Slice Architecture (VSA)

```
src/
  F1Portal.Api/
    Features/
      [Feature]/
        [Operation].cs          # Command/Query + Handler + Response + Endpoint
    Common/
      Behaviors/                # Mediator pipeline behaviors (e.g. ValidationBehavior)
      Persistence/               # AppDbContext, EF configurations
      Extensions/                # Service registration helpers
    Program.cs
tests/
  F1Portal.Tests/
    Features/
      [Feature]/
        [Operation]Tests.cs
    Fixtures/
      ApiFixture.cs              # WebApplicationFactory + Testcontainers
```

Handlers talk directly to `AppDbContext` — no repository/service abstraction layer within a slice. Features do not reference each other directly; shared logic goes in `Common/`.

## Coding Standards

- **C# 14 features** — primary constructors, collection expressions, `field` keyword, records, pattern matching
- **File-scoped namespaces** — always
- **`var` for obvious types** — explicit types when the type isn't clear from context
- **Naming** — PascalCase for public members, `_camelCase` for private fields, suffix async methods with `Async`
- **No regions** — ever
- **No comments for obvious code** — only comment "why", never "what"

## Commands

```bash
# Build
dotnet build

# Run (development)
dotnet run --project src/F1Portal.Api

# Run tests
dotnet test

# Add EF migration
dotnet ef migrations add [Name] --project src/F1Portal.Api

# Apply migrations
dotnet ef database update --project src/F1Portal.Api

# Format check
dotnet format --verify-no-changes

# Check for vulnerable/outdated packages
dotnet list package --vulnerable --include-transitive
```

Package versions are centrally managed in `Directory.Packages.props` — never add a `Version` attribute to a `PackageReference` in a `.csproj`; add/update the version there instead.

## Skills

Load these dotnet-claude-kit skills for context:

- `modern-csharp` — C# 14 language features and idioms
- `vertical-slice` — feature folder structure and Mediator handler patterns
- `minimal-api` — endpoint routing, TypedResults, OpenAPI metadata
- `ef-core` — DbContext patterns, query optimization, migrations
- `testing` — xUnit v3, WebApplicationFactory, Testcontainers
- `error-handling` — Result pattern, ProblemDetails
- `authentication` — JWT bearer setup
- `caching` — HybridCache patterns
- `configuration` — Options pattern, secrets management
- `dependency-injection` — service registration patterns
- `workflow-mastery` — parallel worktrees, verification loops, subagent patterns, context discipline
- `instinct-system` — capture corrections, instincts, and discoveries as persistent learning

## MCP Tools

> **Setup:** Install once globally with `dotnet tool install -g CWM.RoslynNavigator` and register with `claude mcp add --scope user cwm-roslyn-navigator -- cwm-roslyn-navigator --solution ${workspaceFolder}`.

Use `cwm-roslyn-navigator` tools to minimize token consumption:

- **Before modifying a type** — `find_symbol` to locate it, `get_public_api` to understand its surface
- **Before adding a reference** — `find_references` to understand existing usage
- **To find implementations** — `find_implementations` instead of grep for interface/abstract class implementations
- **To check for errors** — `get_diagnostics` after changes

## Workflow

- **Plan first** — enter plan mode for any non-trivial task (3+ steps or architecture decisions). Iterate until the plan is solid before writing code.
- **Verify before done** — run `dotnet build` and `dotnet test` after changes. Use `get_diagnostics` via MCP to catch warnings.
- **Fix bugs autonomously** — investigate and resolve from logs, errors, and failing tests without hand-holding.
- **Stop and re-plan** — if implementation goes sideways, STOP and re-plan rather than pushing through a broken approach.

## Anti-patterns

Do NOT generate code that:

- Defines endpoints in Program.cs — use `IEndpointGroup` per feature with `app.MapEndpoints()` auto-discovery
- Manually wires `MapGroup` calls in Program.cs — Program.cs should never change when adding endpoints
- Uses `DateTime.Now` — use `TimeProvider` injection instead
- Creates `new HttpClient()` — use `IHttpClientFactory`
- Uses `async void` — always return `Task`
- Blocks with `.Result` or `.Wait()` — await instead
- Uses `Results.Ok()` — use `TypedResults.Ok()` for OpenAPI
- Returns domain entities from endpoints — always map to response DTOs
- Creates repository abstractions over EF Core — use `AppDbContext` directly
- Uses in-memory database for tests — use Testcontainers.PostgreSql
- Catches bare `Exception` — catch specific types, let the global handler catch the rest
- Uses string interpolation in log messages — use structured logging templates
- Adds a `Version` attribute to a `PackageReference` in a `.csproj` — versions are centrally managed in `Directory.Packages.props`
