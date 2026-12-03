# ADR-0004: Closing a list never depends on AI processing

- **Status:** Accepted
- **Date:** 2026-12-02

## Context

A future feature lets members photograph the store receipt so that an AI service extracts the
store, total and lines, matches them to list items and records purchase and price history.
AI services can be slow, unavailable or wrong, and receipts use abbreviated product names, often in
a different language from the one used for list items, so they will not match directly.

## Decision

- Closing a list is **synchronous and independent** of any receipt.
- A receipt is attached to a list (open or already closed) via a separate `ReceiptAttached` event.
- Extraction and matching run **asynchronously** in a process manager.
- The AI **proposes** matches; a member **confirms** or corrects them (human in the loop).
- Confirmed matches (e.g. `MLK SEMI-SKM 1L` → milk) are stored and reused, reducing AI calls over time.
- Sensitive receipt data (loyalty card numbers, partial card numbers) is masked before storage or
  sending to any external service.

## Consequences

- The core shopping flow keeps working when AI is unavailable.
- The receipt feature can be added later without changing the closing behaviour.
- Requires a confirmation UI and a mapping store.
