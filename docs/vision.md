# Vision

## Problem

Our household runs on scattered tools:

- The shopping list lives inside **one** Alexa account; the rest of the family cannot see it.
  Amazon shut down the Alexa List Management API on 1 July 2024, so the native list cannot be
  read or synced by any skill or app.
- There is no simple way to see how the house "feels" (temperature, humidity, air quality).
- Utility bills arrive as PDFs from different providers with no consolidated view.

## Goal

Build a small, useful system for our home that is also a deliberate learning project:
modern .NET, Angular, Blazor, DDD, CQRS, Event Sourcing, messaging and cloud — applied only where
they have a real reason to exist.

## Learning goals

| Topic | Where it is practised |
|---|---|
| DDD (aggregates, value objects, ubiquitous language) | Shopping |
| Event Sourcing, "Closing the Books" | Shopping |
| CQRS (commands vs. projections) | Shopping |
| Ports & Adapters | Shopping channels (Alexa, WhatsApp/Telegram, app) |
| Process managers / sagas | Receipt processing (future) |
| Messaging, streaming, time series | Sensors |
| Real-time UI (SignalR) | Sensors dashboard |
| Anti-Corruption Layer, external integrations | Utilities |
| Angular | Shopping PWA |
| Blazor | Sensors / household dashboard |
| Cloud, IaC, CI/CD, observability | Everything, from Phase 4 |

## Principles

1. **Modular monolith first.** Extract a service only when there is a concrete reason, and document
   that reason. ([ADR-0001](adr/0001-modular-monolith-first.md))
2. **The domain owns the truth.** External platforms (Alexa, WhatsApp, AI services) are replaceable
   adapters. ([ADR-0002](adr/0002-domain-independent-of-channels.md))
3. **Decisions are written down** as ADRs before or while coding.
4. **Small, finished increments** over big, unfinished ones.
5. **Official APIs only.** No scraping or unofficial clients that break terms of use.
6. **Privacy by default.** Family data stays minimal; sensitive data is masked (GDPR).
7. **English everywhere, localized at the edges.** Code, docs, commits and ADRs are in English;
   only user-facing text is localized. ([ADR-0005](adr/0005-english-first-localized-interfaces.md))

## Non-goals (for now)

- Multi-tenant / multiple households
- Publishing the Alexa skill in the public store
- A native mobile app (a PWA is enough)
- High availability or scale beyond one family

## Users

- Adults (full access)
- Children (sensors project partners; shopping permissions to be decided)
