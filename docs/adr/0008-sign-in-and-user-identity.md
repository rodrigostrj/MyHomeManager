# ADR-0008: Users sign in with Google or Microsoft; identity is derived from the email

- **Status:** Accepted
- **Date:** 2026-12-07

## Context

The API must know who is calling, so that a user only sees and changes their own list and lists
shared with them. Sharing is by email ([ADR-0007](0007-sharing-lists-between-users.md)), so the
email address is the natural identifier.

The main options:

1. **Own user accounts:** a user table, passwords or magic links, and a sign-up flow. This is more
   code to own and secure than the MVP needs.
2. **External identity providers (OpenID Connect):** users sign in with Google or Microsoft. The
   API only validates ID tokens and reads the verified email.
3. **Provider-specific user ids** (the Google `sub` or Microsoft `oid`): stable, but then sharing by
   email needs a mapping from email to provider id, which needs a user table after all.

## Decision

- The API accepts bearer ID tokens from **Google** and **Microsoft** only. Each provider has its own
  JwtBearer scheme. A policy scheme named `Bearer` chooses between them by the token's `iss` claim.
- The audience is the app's client id for that provider (`Authentication:Google:ClientId`,
  `Authentication:Microsoft:ClientId`). Both must be configured before the API accepts any token.
- Claims are read as they are, not mapped (`MapInboundClaims = false`), so the `email` claim stays
  named `email`.
- A token is rejected if it has an `email_verified` claim that is not `true`.
- The `UserId` is `UserId.FromEmail(email)`: the email is trimmed and lowercased, then mapped to a
  deterministic UUIDv5 under a fixed namespace. The namespace must never change, because every
  stored `UserId` depends on it.
- The `UserId` always comes from the token. A request body never sets the actor.
- There is **no user table**. A user exists in the system as soon as they sign in or are shared a
  list.

## Consequences

- No passwords, no sign-up flow and no user data to store or protect in the MVP.
- Changing an email address on the provider side creates a different `UserId`. The old lists
  belong to the old address. Accepted for the MVP.
- Microsoft work and school accounts may not carry an `email` claim. Such tokens are rejected by the
  policy, and the API returns 403. Handling them (for example, reading the `preferred_username`
  claim) is a known gap and needs a decision before supporting work accounts.
- Because there is no user table, sharing with an address that has no account is possible, and the
  system cannot tell a typo from a real address. The share simply waits for that address to sign in.
- **Alexa:** the Alexa request carries an Alexa user id, not an email. The Alexa skill will need
  OAuth account linking to receive a token for the same user. The adapter must then use the
  `UserId` from that token. Without linking, Alexa cannot access a user's list.
- **WhatsApp and Telegram:** these identify a phone number or chat id, not an email. A link flow is
  needed: the user signs in on the web, gets a one-time code, and sends it to the bot. The bot then
  stores a mapping from chat id to `UserId`. This mapping is an infrastructure concern and does not
  affect the domain ([ADR-0002](0002-domain-independent-of-channels.md)).
- Tests use locally signed tokens and a configured issuer, not Google's or Microsoft's keys, so the
  test suite needs no network access.
