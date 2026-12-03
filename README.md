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

## Planned stack (not final)

.NET 10 (LTS) · .NET Aspire · PostgreSQL + Marten · Angular · Blazor · Azure Container Apps ·
Bicep or Terraform · GitHub Actions · OpenTelemetry
