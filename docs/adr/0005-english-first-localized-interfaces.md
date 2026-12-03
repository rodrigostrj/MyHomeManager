# ADR-0005: English first, localized interfaces

- **Status:** Accepted
- **Date:** 2026-12-02

## Context

Household members may use languages other than English in daily life, while the project
is meant to be shared publicly (GitHub, LinkedIn articles) with an international audience.

## Decision

- **English** for everything technical: code, identifiers, domain language, documentation, ADRs,
  commit messages, logs and API contracts.
- **Localization only at the edges**, where users interact: app UI, chat bot replies, Alexa skill
  interaction model and voice responses. Locales are configurable per interface.
- **User data is never translated**: an item is stored exactly as the member said or typed it
  (no automatic translation).
- Matching across languages (e.g. receipt lines vs. list items written in different languages) is a
  feature of the receipt process, not of the domain model.

## Consequences

- The repository and articles are readable by anyone.
- Each adapter owns its resource files / interaction models per locale.
- The Alexa skill must use the same locale as the household's Echo devices.
