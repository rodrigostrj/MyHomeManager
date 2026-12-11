# ADR-0006: Exactly one open list per owner, enforced by a unique projection

- **Status:** Accepted
- **Date:** 2026-12-07

## Context

[ADR-0003](0003-closing-the-books.md) closes a list and opens the next one. Users never open a list
themselves, so each owner must have exactly one open list at all times. The closing and opening
happen in two event streams. Two concurrent requests could each open a new list for the same owner
(for example, two devices sending "add milk" for the first time, or closing from two places).

Marten can enforce per-stream optimistic concurrency, but not a rule across streams.

## Decision

1. The application layer asks for the owner's open list through `FindOwnOpenListAsync(owner)`.
   If none exists, `OpenMyList` creates list number 1, or the next number after the owner's
   previous list.
2. The current-list read model `CurrentListView` is a document keyed by **owner id**. Its primary
   key makes a second open list for the same owner impossible. Opening a list for an owner with no
   previous list in the session uses `Insert`, which fails if a row already exists. When the owner's
   previous list was closed in the same unit of work, the row is replaced with `Store`.
3. Closing list N and opening list N+1 commit in one unit of work. If a concurrent change
   conflicts, the whole unit fails and the caller gets a 409 (`ConcurrencyConflictException`).
4. Marten's duplicate-document and stream-collision exceptions are translated to
   `ConcurrencyConflictException` in the infrastructure layer, so the application and API never see
   Marten types.

## Consequences

- The "one open list" rule holds even under concurrent first requests. A test runs two first-open
  requests in parallel and checks that exactly one wins.
- A client that loses the race gets a conflict and should retry. The retry finds the list created
  by the winner.
- The projection is the source of truth for "which list is current", so it must be rebuilt
  correctly if the event store is ever replayed. This is why the projection is a document keyed
  by owner, not computed from events on every request.
- Shared lists do not change the rule. A shared user does not get a second open list; they see the
  owner's list (see [ADR-0007](0007-sharing-lists-between-users.md)).
