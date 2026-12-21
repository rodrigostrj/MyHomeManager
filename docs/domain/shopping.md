# Shopping — Domain Model (v0.2)

Scope: the **minimum** model for Phase 1. Receipts, prices, product catalogue and channel identities
are out of scope but the model leaves room for them.

## Ubiquitous language

| Term | Meaning |
|---|---|
| **User** | A person who signs in with a Google or Microsoft account. Identified by their email address. |
| **Owner** | The user a list belongs to. Each user owns at most one open list. |
| **Shared with** | Other users the owner has added to a list. They can act on it but cannot share or unshare it. |
| **Member** | Anyone who can act on a list: the owner or a user it is shared with. |
| **Shopping list** | One shopping cycle (typically one trip to the store). Each owner has exactly one open list at a time. |
| **Item** | Something to buy, with a quantity. |
| **Pending item** | Not bought yet. |
| **Bought item** | Marked as bought during the trip. Stays visible (struck through) until the list is closed. |
| **Carried-over item** | A pending item moved to the next list when the current one is closed. |
| **Close the list** | End the cycle: bought items go to history, pending items are carried over to a new list. |
| **Store** | Where the shopping happened (optional when closing). |
| **List name** | A label for the list, e.g. "Weekly shop". New lists start as "My List". Any member can rename an open list, and the next list keeps the name. |
| **History** | Every closed list the user owned or was shared with when it closed, newest first. |

## Model

```mermaid
classDiagram
    class ShoppingList {
        <<Aggregate Root>>
        ShoppingListId Id
        UserId OwnerId
        int Number
        ListStatus Status
        DateTimeOffset OpenedAt
        DateTimeOffset? ClosedAt
        Store? Store
        Set~UserId~ SharedWith
        List~ListItem~ Items
        +Open(owner, number, carriedItems, sharedWith, at)$
        +CanAccess(user)
        +Share(target, by, at)
        +Unshare(target, by, at)
        +AddItem(name, quantity, by, at)
        +RemoveItem(itemId, by, at)
        +MarkAsBought(itemId, by, at)
        +UndoBought(itemId, by, at)
        +Close(store, by, at)
    }
    class ListItem {
        <<Entity>>
        ItemId Id
        ItemName Name
        Quantity Quantity
        ItemStatus Status
        UserId AddedBy
        UserId? BoughtBy
        ShoppingListId? CarriedOverFrom
    }
    class ItemName { <<Value Object>> }
    class Quantity { <<Value Object>> }
    class Store { <<Value Object>> }
    class ListStatus { <<enum>> Open; Closed }
    class ItemStatus { <<enum>> Pending; Bought }

    ShoppingList "1" *-- "0..*" ListItem
    ListItem --> ItemName
    ListItem --> Quantity
    ShoppingList --> Store
```

### Aggregate root: `ShoppingList`

One instance = one shopping cycle of one owner. It is the consistency boundary for its items; items
are never changed from outside the aggregate. Every command checks, in this order, that the actor
can access the list (owner or shared with), that the list is open, and (for sharing) that the
actor is the owner.

### Entity: `ListItem`

Has its own `ItemId` because the same name can legitimately appear twice in one list
(milk bought, then milk needed again). `CarriedOverFrom` records that the item came from the
previous list, enabling insights such as "detergent was carried over three times".

### Value objects

| Value object | Rules |
|---|---|
| `ShoppingListId`, `ItemId` | Strongly-typed IDs |
| `UserId` | Derived from the user's email: trimmed, lowercased, then mapped to a deterministic UUIDv5. The same email always gives the same `UserId`, so no user table is needed (see ADR-0008) |
| `ItemName` | Not empty, max length, trimmed. Comparison ignores case and accents ("Café" = "cafe") |
| `Quantity` | Integer ≥ 1, default 1. No unit in the MVP so that quantities can always be summed |
| `Store` | A name in the MVP (e.g. "Corner Market"). May become an entity later |
| `ListName` | Trimmed, 1 to 60 characters. Defaults to "My List" |

## Behaviour and rules

| Operation | Rules | Events |
|---|---|---|
| `Open` | Creates list number N for the owner, including carried-over items and the current shares. The owner is never in `SharedWith` | `ShoppingListOpened` |
| `Share` | Owner only. The target must be a different user. Sharing with someone already on the list does nothing | `ListShared` |
| `Unshare` | Owner only. Removing someone who is not on the list does nothing | `ListUnshared` |
| `AddItem` | Actor must be a member; list open. If a **pending** item with the same name exists, its quantity is increased instead of adding a new item. If the existing item is **bought**, a new pending item is added. Every addition goes through an *item addition policy* (accepts everything in the MVP) | `ItemAdded` or `ItemQuantityIncreased` |
| `Rename` | Actor must be a member; list open. Same name changes nothing | `ListRenamed` |
| `EditItem` | Actor must be a member; list open; item must be **pending**. Changes the name and/or the quantity (quantity is replaced, not added). The new name must not match another pending item. Omitted values stay. Nothing changed means no event | `ItemEdited` |
| `RemoveItem` | Actor must be a member; list open; item must be **pending**. To remove a bought item, undo the purchase first | `ItemRemoved` |
| `MarkAsBought` | Actor must be a member; list open; item must be pending | `ItemMarkedAsBought` |
| `UndoBought` | Actor must be a member; list open; item must be bought | `ItemBoughtUndone` |
| `Close` | Actor must be a member; list open; **at least one item must be bought**. A list is never closed empty. Pending items become carried-over | `ShoppingListClosed` |

Only the owner can share or unshare. Members who are not the owner can add, buy, undo, remove and
close, as the owner can.

### Invariants across aggregates

**Each owner has exactly one open list.** Closing list N and opening list N+1 (with the carried-over
items and the same shares) happens in the same transaction in the `CloseShoppingList` handler. A
unique index on the current-list projection (keyed by owner) acts as a safety net. See ADR-0006.

**Sharing is a read-and-act grant, not a transfer.** Membership is kept by a separate projection so
that "lists I can access" is a single query. Closing a list removes the shares from the closed
list; the next list inherits them. See ADR-0007.

## Domain events

```
ShoppingListOpened     (ListId, OwnerId, Number, CarriedOverItems[], SharedWith[], At)
ListShared             (ListId, SharedWith, By, At)
ListUnshared           (ListId, RemovedUser, By, At)
ItemAdded              (ListId, ItemId, Name, Quantity, AddedBy, At)
ItemQuantityIncreased  (ListId, ItemId, Added, NewQuantity, By, At)
ItemRemoved            (ListId, ItemId, RemovedBy, At)
ItemMarkedAsBought     (ListId, ItemId, BoughtBy, At)
ItemBoughtUndone       (ListId, ItemId, By, At)
ListRenamed            (ListId, Name, By, At)
ItemEdited             (ListId, ItemId, Name, Quantity, By, At)
ShoppingListClosed     (ListId, Store?, BoughtItemIds[], CarriedOverItemIds[], ClosedBy, At)
```

The **channel** (Alexa, WhatsApp, app…) is not domain data: it is stored in event **metadata**
together with correlation/causation IDs. See [ADR-0002](../adr/0002-domain-independent-of-channels.md).

## Commands (write side)

Every command carries the **actor** (`By`): the user making the request, taken from their sign-in
token, never from the request body. The target is always a list ID.

```
OpenMyList          (Owner)                         → returns the owner's open list ID, opening one if needed
AddItem             (ListId, Name, Quantity?, By)
RemoveItem          (ListId, ItemId, By)
MarkItemAsBought    (ListId, ItemId, By)
UndoItemBought      (ListId, ItemId, By)
CloseShoppingList   (ListId, Store?, By)
ShareList           (ListId, Target, By)            → owner only
UnshareList         (ListId, Target, By)            → owner only
RenameList          (ListId, By, Name)
EditItem            (ListId, ItemId, By, Name?, Quantity?)   → at least one of Name or Quantity
```

## Queries (read side)

```
GetHistory          (By)                            → closed lists the user was a member of, newest first
```

Queries: `GetCurrentList(Owner)`, `GetList(ListId, By)`, `GetAccessibleLists(By)`.

Channels such as Alexa do not know list IDs. Their adapters will resolve the speaking user to a
`UserId` and then use `OpenMyList` to find that user's open list.

## Projections (read side)

| Read model | Key | Used by |
|---|---|---|
| `CurrentListView` | Owner | "My list": pending **and** bought items. Alexa reads only pending items aloud |
| `ListMembershipView` | List + user | "Lists shared with me" and the access check for members |
| `ListHistoryView` | List | Closed lists: date, store, bought and carried-over counts |

## Edge cases

| Situation | Behaviour |
|---|---|
| A shared user adds an item while the owner is in the store | Goes to the current open list; the owner is notified (future) |
| Item added after the list was closed | Goes to the owner's new open list |
| Two devices open "my list" at the same time | Only one open list is created; the second request gets the first list |
| Owner shares with an email that has never signed in | Allowed. The share applies once that person signs in with the same email |
| Owner shares with themselves | Rejected |
| Shared user tries to share the list | Rejected: only the owner can share |
| "Add milk" while milk is pending | Quantity increased |
| "Add milk" while milk is bought | New pending item |
| Close with nothing bought | Rejected: "nothing has been bought yet" |
| Want to clear the list | Remove the pending items one by one |
| Accidental "bought" tap | `UndoBought` |

## Out of scope (planned extension points)

| Feature | Extension point |
|---|---|
| Approval / restrictions on additions | Item addition policy + a new `AwaitingApproval` item status |
| Units (kg, L) | Richer `Quantity` value object |
| Receipt photo and AI extraction | `ReceiptAttached` event on a closed list + async process manager ([ADR-0004](../adr/0004-closing-never-depends-on-ai.md)) |
| Product catalogue, price history | New "Prices" bounded context fed by processed receipts |
| Automatic closing | Timeout policy after inactivity |
| Channel identities | `ChannelIdentity` mapping (Alexa user ID / phone number → `UserId`), created by a link flow ([ADR-0008](../adr/0008-sign-in-and-user-identity.md)) |
| Shared lists between owners (one list, several owners) | A list-level role instead of a single owner |

## Proposed solution layout

```
src/
├── Shopping.Domain          → aggregate, value objects, events (plain C#, no dependencies)
├── Shopping.Application     → commands, queries, handlers, ports (repository interfaces)
├── Infrastructure/
│   └── Shopping.Repository  → Marten event store, projections
└── Presentation/
    └── Shopping.Api         → HTTP endpoints, sign-in; later the Alexa/chat adapters
```

`Shopping.Domain` references nothing: not Marten, not ASP.NET. The aggregate is tested with
Given (events) / When (command) / Then (events) tests, without a database.
