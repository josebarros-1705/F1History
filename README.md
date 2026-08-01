# F1Portal

A .NET 10 Minimal API and React frontend for Formula 1 data — the full history
(1950–present) alongside the current championship.

## Running locally

Three pieces: Postgres in Docker, the API from Rider, the frontend from a terminal.

### 1. Postgres

```bash
docker compose up -d
```

That starts **only Postgres**. The `api` service is behind the `container` profile, so it
will not start alongside the copy you run from Rider. To run the whole stack in Docker
instead, use `docker compose --profile container up --build`.

### 2. API (Rider)

Run the **`http`** profile. It binds `http://localhost:5249`, which is what the frontend
proxies to. Equivalent from a terminal:

```bash
dotnet run --project src/F1Portal.Api --launch-profile http
```

In Development the API applies EF migrations on startup, so a new migration needs no
separate step. Scalar API docs are at `/scalar/v1`.

**First run against an empty database takes a few minutes.** The import scheduler pulls the
full history from Jolpica-F1 — roughly 27 requests covering 78 circuits, 1172 races and
1160 winners. The homepage stays empty until it finishes; watch for:

```
Imported 78 circuits, 42 with track geometry
Imported 1172 races
Imported 1160 race winners
Refreshed season 2026: 23 races, 11 winners, 22 driver standings
```

Afterwards the scheduler refreshes the current season daily and the full history monthly.

### 3. Frontend

```bash
cd client
npm install
npm run dev
```

Serves `http://localhost:5173` and proxies `/api` to `5249`.

**Node 20.19 or newer is required** — Vite 8's bundler imports `styleText` from `node:util`,
which older versions do not export, and the failure message does not mention Node. The
repo pins the version in `client/.nvmrc`:

```bash
nvm use
```

## Testing

```bash
dotnet test
```

Integration tests need Docker running — they start a real Postgres via Testcontainers. No
test contacts a live third-party API. CI enforces **85% branch coverage**:

```bash
dotnet test --configuration Release --coverage --coverage-output-format cobertura \
  --coverage-settings codecoverage.settings.xml --results-directory ./coverage
reportgenerator -reports:"coverage/**/*.cobertura.xml" -targetdir:coveragereport
python3 .github/scripts/check_coverage.py coveragereport/Cobertura.xml 85
```

## Troubleshooting

| Symptom | Cause |
|---|---|
| Frontend loads but every panel is empty | The API is not running on 5249, or the first import has not finished |
| `styleText` SyntaxError from Vite | Node older than 20.19 — run `nvm use` in `client/` |
| `relation "..." does not exist` | Migrations not applied; run the API in Development, or `dotnet ef database update --project src/F1Portal.Api` |
| API endpoints 404 but `/api/drivers` works | A stale containerised API is answering — `docker compose stop api` |
| Port 5249 already in use | Another API instance is running; stop it before launching from Rider |

## Documentation

- `docs/specs/` — feature specifications; code follows the approved spec
- `DESIGN.md` — frontend design system
- `PRODUCT.md` — product context and principles
- `CLAUDE.md` — architecture and coding standards
