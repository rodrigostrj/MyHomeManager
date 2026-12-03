# ADR-0003: Shopping lists follow the "Closing the Books" pattern

- **Status:** Accepted
- **Date:** 2026-12-02

## Context

Two natural models exist for a household list:

1. A **continuous list** that is never closed. Simple, but an event-sourced stream that grows
   forever, and no notion of "this shopping trip".
2. A **list per trip**. Clear lifecycle and history, but someone must open a new list, and items
   added "between lists" have nowhere to go.

## Decision

Use a hybrid based on the event-sourcing pattern **"Closing the Books"**:

- Each `ShoppingList` is a short-lived stream representing one cycle.
- There is always exactly one open list per household; users never "open" a list.
- Closing a list records what was bought and carries pending items over to a new list.
- A list can only be closed when at least one item is bought.

## Consequences

- Users perceive a single, always-open list.
- Streams stay small: no snapshots needed to load the current list.
- History is naturally grouped by shopping trip (store, date, carried-over items).
- Requires guaranteeing "exactly one open list per household" across two streams (see ADR-0006).
