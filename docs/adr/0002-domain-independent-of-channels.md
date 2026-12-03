# ADR-0002: The domain is independent of input channels

- **Status:** Accepted
- **Date:** 2026-12-02

## Context

The shopping list will be used through several channels: an Alexa custom skill, a chat bot
(Telegram and/or WhatsApp) and an Angular PWA. These platforms change their rules: Amazon shut down
the Alexa List Management API in July 2024, and Meta changes WhatsApp Business Platform pricing and
policies regularly.

## Decision

Apply **Ports & Adapters**:

- The Shopping domain and application layers know nothing about channels.
- Each channel is an adapter that translates its input (intent JSON, chat message, HTTP request)
  into the same application commands.
- MyHomeManager is the **source of truth** for lists. The native Alexa list is not used.
- The originating channel is recorded only in event **metadata**, not in domain events.
- Only official platform APIs are used.

## Consequences

- Adding or replacing a channel does not touch the domain.
- Each adapter owns its platform concerns: request signature validation, response format,
  session handling, rate limits.
- Users must say the skill's invocation name on Alexa ("Alexa, ask my home manager to add milk";
  the invocation name is localized per locale),
  which is less natural than the native list. This is accepted.
