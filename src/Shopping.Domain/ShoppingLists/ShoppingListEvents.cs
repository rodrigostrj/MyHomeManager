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
    UserId AddedBy,
    ShoppingListId FromListId);

public sealed record ShoppingListOpened(
    ShoppingListId ListId,
    UserId OwnerId,
    int Number,
    IReadOnlyList<CarriedOverItem> CarriedOverItems,
    IReadOnlyList<UserId> SharedWith,
    DateTimeOffset At,
    ListName? Name = null) : IDomainEvent;

public sealed record ListRenamed(
    ShoppingListId ListId,
    ListName Name,
    UserId By,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemAdded(
    ShoppingListId ListId,
    ItemId ItemId,
    ItemName Name,
    Quantity Quantity,
    UserId AddedBy,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemQuantityIncreased(
    ShoppingListId ListId,
    ItemId ItemId,
    Quantity Added,
    Quantity NewQuantity,
    UserId By,
    DateTimeOffset At) : IDomainEvent;

/// <summary>An item's name and quantity after an edit. Carries the full new state, so replay needs no diffing.</summary>
public sealed record ItemEdited(
    ShoppingListId ListId,
    ItemId ItemId,
    ItemName Name,
    Quantity Quantity,
    UserId By,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemRemoved(
    ShoppingListId ListId,
    ItemId ItemId,
    UserId RemovedBy,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemMarkedAsBought(
    ShoppingListId ListId,
    ItemId ItemId,
    UserId BoughtBy,
    DateTimeOffset At) : IDomainEvent;

public sealed record ItemBoughtUndone(
    ShoppingListId ListId,
    ItemId ItemId,
    UserId By,
    DateTimeOffset At) : IDomainEvent;

public sealed record ListShared(
    ShoppingListId ListId,
    UserId SharedWith,
    UserId By,
    DateTimeOffset At) : IDomainEvent;

public sealed record ListUnshared(
    ShoppingListId ListId,
    UserId RemovedUser,
    UserId By,
    DateTimeOffset At) : IDomainEvent;

public sealed record ShoppingListClosed(
    ShoppingListId ListId,
    Store? Store,
    IReadOnlyList<ItemId> BoughtItemIds,
    IReadOnlyList<ItemId> CarriedOverItemIds,
    UserId ClosedBy,
    DateTimeOffset At) : IDomainEvent;
