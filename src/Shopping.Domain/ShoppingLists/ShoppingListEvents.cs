using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.ShoppingLists;

/// <summary>
/// A pending item moved from a closed list into the new one. The caller assigns its new
/// <see cref="ItemId"/>, so that the event carries everything needed to replay it.
/// </summary>
public sealed record CarriedOverItem(
    ItemId ItemId,
    ItemName Name,
    Quantity Quantity,
    MemberId AddedBy,
    ShoppingListId FromListId);

public sealed record ShoppingListOpened(
    ShoppingListId ListId,
    HouseholdId HouseholdId,
    int Number,
    IReadOnlyList<CarriedOverItem> CarriedOverItems,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemAdded(
    ShoppingListId ListId,
    ItemId ItemId,
    ItemName Name,
    Quantity Quantity,
    MemberId AddedBy,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemQuantityIncreased(
    ShoppingListId ListId,
    ItemId ItemId,
    Quantity Added,
    Quantity NewQuantity,
    MemberId By,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemRemoved(
    ShoppingListId ListId,
    ItemId ItemId,
    MemberId RemovedBy,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemMarkedAsBought(
    ShoppingListId ListId,
    ItemId ItemId,
    MemberId BoughtBy,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemBoughtUndone(
    ShoppingListId ListId,
    ItemId ItemId,
    MemberId By,
    DateTimeOffset At) : IDomainEvent;

public sealed record ShoppingListClosed(
    ShoppingListId ListId,
    Store? Store,
    IReadOnlyList<ItemId> BoughtItemIds,
    IReadOnlyList<ItemId> CarriedOverItemIds,
    MemberId ClosedBy,
    DateTimeOffset At) : IDomainEvent;
