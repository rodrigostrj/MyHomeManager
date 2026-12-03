# ADR-0001: Modular monolith first

- **Status:** Accepted
- **Date:** 2026-12-02

## Context

One goal of MyHomeManager is to practise microservices. However, the system serves one family, has a
single developer and very low load. Starting with distributed services would add network failures,
deployment complexity and operational cost with no functional benefit.

## Decision

Start as a **modular monolith**: one deployable, with each bounded context (Shopping, Sensors,
Utilities) in its own modules with explicit boundaries:

- No shared database tables between contexts.
- Contexts communicate through public contracts (commands, integration events), never by
  referencing each other's internals.

A context is extracted into a separate service only when there is a concrete reason (different
scaling, technology, release cadence or failure isolation), documented in a new ADR.

## Consequences

- Simple local development and deployment in the early phases.
- Boundaries are enforced by project references and, later, architecture tests.
- Extraction remains possible and becomes a deliberate, documented step — and an article.
