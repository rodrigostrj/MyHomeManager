# ADR-0007: A list has one owner and may be shared with other users

- **Status:** Accepted
- **Date:** 2026-12-07

## Context

Lists are personal: each user has one open list ([ADR-0006](0006-one-open-list-per-owner.md)).
In practice, two people in the same home need to shop from the same list, and either of them
should be able to add an item or tick it off. The model must also avoid making the list a
household-wide shared object, because that brings back the ambiguity the "household" concept had.

Options considered:

1. **Shared ownership:** a list has several owners. Every member can share it. Simple to explain,
   but deciding who can close, share or delete becomes unclear.
2. **Single owner plus shared members:** one owner, who alone can share or unshare. Members can act
   on the list but cannot change who has access.
3. **Household object:** a group entity with members and lists under it. This needs a group model,
   invitations and membership management, which the MVP does not need.

## Decision

Option 2. Concretely:

- A `ShoppingList` has one `OwnerId` and a set `SharedWith` of other users.
- Only the owner can `Share` or `Unshare`. A shared user cannot.
- Members can `AddItem`, `RemoveItem`, `MarkAsBought`, `UndoBought` and `Close`.
- Sharing is by email. The target is identified by `UserId.FromEmail` (see ADR-0008). The owner
  cannot share with themselves. Sharing is idempotent.
- `SharedWith` never contains the owner, so the owner is never listed as a member of their own list.
- Closing a list removes the shares from that closed list. The next list opened by the owner
  inherits the current `SharedWith`, so the people shopping together keep access without asking
  again.
- A `ListMembershipView` (keyed by list and user) answers "which lists can this user access" with
  one query and is the check for `GetList`.

## Consequences

- "Who can change the sharing" has one answer: the owner. There is no need to model roles in the MVP.
- The owner is a single point of control. If the owner leaves the household, their list has to be
  handled by hand. This is a known limitation and is listed as out of scope in the domain model.
- A shared user may not see a list they can access until they sign in, because access is checked
  against their email. Shares to addresses that never sign in simply never match.
- Because there is no user table, the system cannot check that an email belongs to a real account.
  Sharing with any valid email address is allowed. The effect is limited to that address's sign-in.
- Two people who each own a list and want one combined list must agree which list to use. A
  combined list would need a new model (a list with several owners), and is out of scope.
