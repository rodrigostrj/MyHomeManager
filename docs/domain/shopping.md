# Shopping — Domain Model (v0.1)

Scope: the **minimum** model for Phase 1. Receipts, prices, product catalogue and channel identities
are out of scope but the model leaves room for them.

## Ubiquitous language

| Term | Meaning |
|---|---|
| **Household** | The family that shares lists. One household in the MVP. |
| **Member** | A person in the household who can act on lists. |
| **Shopping list** | One shopping cycle (typically one trip to the store). There is always exactly one open list per household. |
| **Item** | Something the household needs to buy, with a quantity. |
| **Pending item** | Not bought yet. |
| **Bought item** | Marked as bought during the trip. Stays visible (struck through) until the list is closed. |
| **Carried-over item** | A pending item moved to the next list when the current one is closed. |
| **Close the list** | End the cycle: bought items go to history, pending items are carried over to a new list. |
| **Store** | Where the shopping happened (optional when closing). |

## Model

```mermaid
classDiagram
    class ShoppingList {
        <<Aggregate Root>>
        ShoppingListId Id
        HouseholdId HouseholdId
        int Number
        ListStatus Status
        DateTimeOffset OpenedAt
        DateTimeOffset? ClosedAt
        Store? Store
        List~ListItem~ Items
        +Open(householdId, number, carriedItems)$
        +AddItem(name, quantity, by)
        +RemoveItem(itemId, by)
        +MarkAsBought(itemId, by)
        +UndoBought(itemId, by)
        +Close(store, by)
    }
    class ListItem {
        <<Entity>>
        ItemId Id
        ItemName Name
        Quantity Quantity
        ItemStatus Status
        MemberId AddedBy
        MemberId? BoughtBy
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

One instance = one shopping cycle. It is the consistency boundary for its items; items are never
changed from outside the aggregate.

### Entity: `ListItem`

Has its own `ItemId` because the same name can legitimately appear twice in one list
(milk bought, then milk needed again). `CarriedOverFrom` records that the item came from the
previous list, enabling insights such as "detergent was carried over three times".

### Value objects

| Value object | Rules |
|---|---|
| `ShoppingListId`, `ItemId`, `HouseholdId`, `MemberId` | Strongly-typed IDs |
| `ItemName` | Not empty, max length, trimmed. Comparison ignores case and accents ("Café" = "cafe") |
| `Quantity` | Integer ≥ 1, default 1. No unit in the MVP so that quantities can always be summed |
| `Store` | A name in the MVP (e.g. "Corner Market"). May become an entity later |

## Behaviour and rules

| Operation | Rules | Events |
|---|---|---|
| `Open` | Creates list number N for the household, including carried-over items | `ShoppingListOpened` |
| `AddItem` | List must be open. If a **pending** item with the same name exists, its quantity is increased instead of adding a new item. If the existing item is **bought**, a new pending item is added. Every addition goes through an *item addition policy* (accepts everything in the MVP) | `ItemAdded` or `ItemQuantityIncreased` |
| `RemoveItem` | List open; item must be **pending**. To remove a bought item, undo the purchase first | `ItemRemoved` |
| `MarkAsBought` | List open; item must be pending | `ItemMarkedAsBought` |
| `UndoBought` | List open; item must be bought | `ItemBoughtUndone` |
| `Close` | List open; **at least one item must be bought** — a list is never closed empty. Pending items become carried-over | `ShoppingListClosed` |

### Invariant across aggregates

**There is always exactly one open list per household.** Closing list N and opening list N+1 (with
the carried-over items) happens in the same transaction in the `CloseShoppingList` handler.
A unique index on the current-list projection acts as a safety net. *(To be recorded in ADR-0006.)*

## Domain events

```
ShoppingListOpened     (ListId, HouseholdId, Number, CarriedOverItems[], At)
ItemAdded              (ListId, ItemId, Name, Quantity, AddedBy, At)
ItemQuantityIncreased  (ListId, ItemId, Added, NewQuantity, By, At)
ItemRemoved            (ListId, ItemId, RemovedBy, At)
ItemMarkedAsBought     (ListId, ItemId, BoughtBy, At)
ItemBoughtUndone       (ListId, ItemId, By, At)
ShoppingListClosed     (ListId, Store?, BoughtItemIds[], CarriedOverItemIds[], ClosedBy, At)
```

The **channel** (Alexa, WhatsApp, app…) is not domain data: it is stored in event **metadata**
together with correlation/causation IDs. See [ADR-0002](../adr/0002-domain-independent-of-channels.md).

## Commands (write side)

```
AddItem             (HouseholdId, Name, Quantity?, MemberId)
RemoveItem          (HouseholdId, ItemId, MemberId)
MarkItemAsBought    (HouseholdId, ItemId, MemberId)
UndoItemBought      (HouseholdId, ItemId, MemberId)
CloseShoppingList   (HouseholdId, Store?, MemberId)
```

Commands target the **household**, not a list ID: a person talking to Alexa does not know
"list #12". The handler resolves the household's open list.

## Projections (read side)

| Read model | Used by |
|---|---|
| `CurrentListView` | App, bots and Alexa. Shows pending **and** bought items (bought are struck through in the UI). Alexa reads only pending items aloud |
| `ListHistoryView` | Closed lists: date, store, bought and carried-over counts |

## Edge cases

| Situation | Behaviour |
|---|---|
| Someone adds an item while another member is in the store | Goes to the current open list; the shopper is notified (future) |
| Item added after the list was closed | Goes to the new open list |
| "Add milk" while milk is pending | Quantity increased |
| "Add milk" while milk is bought | New pending item |
| Close with nothing bought | Rejected: "nothing has been bought yet" |
| Want to clear the list | Remove the pending items one by one |
| Accidental "bought" tap | `UndoBought` |

## Out of scope (planned extension points)

| Feature | Extension point |
|---|---|
| Approval / restrictions on additions (e.g. some members' additions need approval) | Item addition policy + a new `AwaitingApproval` item status |
| Units (kg, L) | Richer `Quantity` value object |
| Receipt photo and AI extraction | `ReceiptAttached` event on a closed list + async process manager ([ADR-0004](../adr/0004-closing-never-depends-on-ai.md)) |
| Product catalogue, price history | New "Prices" bounded context fed by processed receipts |
| Automatic closing | Timeout policy after inactivity |
| Channel identities | `ChannelIdentity` mapping (Alexa user ID / phone number → `MemberId`) |

## Proposed solution layout

```
src/
├── Shopping.Domain          → aggregate, value objects, events (plain C#, no dependencies)
├── Shopping.Application     → commands, handlers, ports (repository interfaces)
├── Shopping.Infrastructure  → Marten event store, projections
└── MyHomeManager.Api        → HTTP endpoints; later the Alexa/chat adapters
```

`Shopping.Domain` references nothing — not Marten, not ASP.NET. The aggregate is tested with
Given (events) / When (command) / Then (events) tests, without a database.
