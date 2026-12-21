# MyHomeManager

A small, real-world playground for managing a home — and a place to practise
modern .NET architecture deliberately, from day one.

> **Status:** Phase 0 — design only, no code yet.

## What it is

MyHomeManager helps a household with three everyday problems:

| Context | Problem it solves | Main learning focus |
|---|---|---|
| **Shopping** | A shared family shopping list, fed by voice (Alexa), chat (WhatsApp/Telegram) and a mobile app | DDD, Event Sourcing, CQRS, Ports & Adapters, Angular |
| **Sensors** | Temperature, humidity and CO₂ around the house — a hands-on, family-friendly hardware project | IoT, messaging, time series, real-time UI, Blazor |
| **Utilities** | Water, energy and telecom bills from different providers, and public energy prices | Integration, Anti-Corruption Layer, document/AI extraction |

## Why it exists

1. **Solve a real problem at home** — users with real opinions keep the scope honest.
2. **Practise good engineering on purpose** — decisions are written down (ADRs) before code.
3. **Write about it** — each phase should produce something worth sharing (see the roadmap).

## Documentation

- [Vision](docs/vision.md) — goals, non-goals, principles
- [Roadmap](docs/roadmap.md) — phases and article ideas
- [Shopping domain model](docs/domain/shopping.md) — language, aggregate, events, rules
- [Architecture Decision Records](docs/adr/README.md)

## Local development

Needs Docker and the .NET 10 SDK. From the repository root:

```bash
cp .env.example .env   # once: set POSTGRES_PASSWORD (.env is git-ignored)
make dev               # start PostgreSQL in Docker, then the API with Swagger at http://localhost:5183/swagger
make test              # run all test projects
make help              # list every command (the Makefile is the source of truth)
```

The API's secrets are kept in .NET user secrets, not in the repository. Set the database connection
string (use the same password as in `.env`) and the Google settings once:

```bash
dotnet user-secrets set "ConnectionStrings:Shopping" "Host=localhost;Port=5432;Database=myhomemanager;Username=postgres;Password=<POSTGRES_PASSWORD>" --project src/Presentation/Shopping.Api
dotnet user-secrets set "Authentication:Google:ClientId" "<your Google web client id>" --project src/Presentation/Shopping.Api
dotnet user-secrets set "Authentication:Google:ClientSecret" "<your Google client secret>" --project src/Presentation/Shopping.Api
```

Sign-in uses Google or Microsoft tokens. The Microsoft client id (`Authentication:Microsoft:ClientId`)
is set the same way.

### Telemetry (OpenTelemetry)

The API emits OpenTelemetry logs, traces and metrics: ASP.NET Core requests, outgoing HTTP calls
(such as Google token checks), Marten and Npgsql database calls, and .NET runtime metrics. In
Development (`make run` / `make dev`) they are written to the console by the OpenTelemetry console
exporter, which replaces the default console logger. Turn it off with `Telemetry:ConsoleExporter`
set to `false`. Metrics print every 60 seconds; for a faster loop, run
`OTEL_METRIC_EXPORT_INTERVAL=5000 make run`. The setup lives in
`src/Presentation/Shopping.Api/Telemetry/ShoppingTelemetry.cs`.

### Web app (PWA)

The Angular PWA lives in [src/Presentation/Shopping.Web](src/Presentation/Shopping.Web/README.md) and needs
Node.js 22.22+ or 24.15+. With the API running (`make dev`), run `make web` and open http://localhost:4200.
Put the same client ids in `src/Presentation/Shopping.Web/public/config.local.json` (git-ignored).
Step by step, including the Google Cloud console: [docs/local-setup.md](docs/local-setup.md).
`make web-test` runs its unit tests.

The stored events from the earlier household model are not compatible. After pulling this change,
run `make reset` once to drop the local database.

## Planned stack (not final)

.NET 10 (LTS) · .NET Aspire · PostgreSQL + Marten · Angular · Blazor · Azure Container Apps ·
Bicep or Terraform · GitHub Actions · OpenTelemetry
