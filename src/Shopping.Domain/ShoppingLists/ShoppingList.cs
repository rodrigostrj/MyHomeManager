using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.ShoppingLists;

/// <summary>
/// One shopping cycle (usually one trip to the store). The aggregate root and the consistency
/// boundary for its items. Event-sourced: commands raise events, and state is derived by applying them.
/// </summary>
public sealed class ShoppingList
{
    private readonly List<ListItem> _items = [];
    private readonly List<IDomainEvent> _uncommittedEvents = [];

    private ShoppingList()
    {
    }

    public ShoppingListId Id { get; private set; }

    public HouseholdId HouseholdId { get; private set; }

    public int Number { get; private set; }

    public ListStatus Status { get; private set; }

    public DateTimeOffset OpenedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public Store? Store { get; private set; }

    public IReadOnlyList<ListItem> Items => _items;

    public IEnumerable<ListItem> PendingItems => _items.Where(item => item.Status == ItemStatus.Pending);

    public IEnumerable<ListItem> BoughtItems => _items.Where(item => item.Status == ItemStatus.Bought);

    public IReadOnlyList<IDomainEvent> UncommittedEvents => _uncommittedEvents;

    /// <summary>Opens list number <paramref name="number"/> for a household, with the items carried over.</summary>
    public static ShoppingList Open(
        HouseholdId householdId,
        int number,
        IEnumerable<CarriedOverItem> carriedOverItems,
        DateTimeOffset at)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentNullException.ThrowIfNull(carriedOverItems);

        var list = new ShoppingList();
        list.Raise(new ShoppingListOpened(
            ShoppingListId.New(),
            householdId,
            number,
            carriedOverItems.ToList(),
            at));

        return list;
    }

    /// <summary>Rebuilds a list from its recorded events. Nothing is marked as uncommitted.</summary>
    public static ShoppingList Replay(IEnumerable<IDomainEvent> history)
    {
        ArgumentNullException.ThrowIfNull(history);

        var list = new ShoppingList();

        foreach (var @event in history)
            list.Apply(@event);

        return list;
    }

    /// <summary>
    /// Adds an item. If a pending item with the same name exists, its quantity grows instead.
    /// If the existing one is bought, a new pending item is added.
    /// </summary>
    public void AddItem(
        ItemName name,
        MemberId by,
        DateTimeOffset at,
        Quantity? quantity = null,
        IItemAdditionPolicy? policy = null)
    {
        EnsureOpen();

        var amount = quantity ?? Quantity.One;

        if (!(policy ?? AcceptAllItemAdditions.Instance).CanAdd(this, name, amount, by))
            throw new ItemAdditionRejectedException(name);

        var pending = PendingItems.FirstOrDefault(item => item.Name == name);

        if (pending is not null)
        {
            Raise(new ItemQuantityIncreased(
                Id,
                pending.Id,
                amount,
                pending.Quantity.Add(amount),
                by,
                at));
        }
        else
        {
            Raise(new ItemAdded(Id, ItemId.New(), name, amount, by, at));
        }
    }

    public void RemoveItem(ItemId itemId, MemberId by, DateTimeOffset at)
    {
        EnsureOpen();

        var item = FindItem(itemId);

        if (item.Status != ItemStatus.Pending)
            throw new ItemNotPendingException(itemId);

        Raise(new ItemRemoved(Id, itemId, by, at));
    }

    public void MarkAsBought(ItemId itemId, MemberId by, DateTimeOffset at)
    {
        EnsureOpen();

        var item = FindItem(itemId);

        if (item.Status != ItemStatus.Pending)
            throw new ItemNotPendingException(itemId);

        Raise(new ItemMarkedAsBought(Id, itemId, by, at));
    }

    public void UndoBought(ItemId itemId, MemberId by, DateTimeOffset at)
    {
        EnsureOpen();

        var item = FindItem(itemId);

        if (item.Status != ItemStatus.Bought)
            throw new ItemNotBoughtException(itemId);

        Raise(new ItemBoughtUndone(Id, itemId, by, at));
    }

    /// <summary>
    /// Closes the list. At least one item must be bought. Pending items become carried over
    /// and must be moved to the next list by the caller, in the same transaction.
    /// </summary>
    public void Close(Store? store, MemberId by, DateTimeOffset at)
    {
        EnsureOpen();

        if (!BoughtItems.Any())
            throw new NothingBoughtException();

        Raise(new ShoppingListClosed(
            Id,
            store,
            BoughtItems.Select(item => item.Id).ToList(),
            PendingItems.Select(item => item.Id).ToList(),
            by,
            at));
    }

    private void Raise(IDomainEvent @event)
    {
        Apply(@event);
        _uncommittedEvents.Add(@event);
    }

    private void Apply(IDomainEvent @event)
    {
        switch (@event)
        {
            case ShoppingListOpened opened:
                Id = opened.ListId;
                HouseholdId = opened.HouseholdId;
                Number = opened.Number;
                Status = ListStatus.Open;
                OpenedAt = opened.At;

                foreach (var carried in opened.CarriedOverItems)
                {
                    _items.Add(new ListItem(
                        carried.ItemId,
                        carried.Name,
                        carried.Quantity,
                        carried.AddedBy,
                        carried.FromListId));
                }
                break;

            case ItemAdded added:
                _items.Add(new ListItem(added.ItemId, added.Name, added.Quantity, added.AddedBy, null));
                break;

            case ItemQuantityIncreased increased:
                FindItem(increased.ItemId).SetQuantity(increased.NewQuantity);
                break;

            case ItemRemoved removed:
                _items.Remove(FindItem(removed.ItemId));
                break;

            case ItemMarkedAsBought bought:
                FindItem(bought.ItemId).MarkBought(bought.BoughtBy);
                break;

            case ItemBoughtUndone undone:
                FindItem(undone.ItemId).UndoBought();
                break;

            case ShoppingListClosed closed:
                Status = ListStatus.Closed;
                ClosedAt = closed.At;
                Store = closed.Store;
                break;

            default:
                throw new InvalidOperationException($"Unknown event type '{@event.GetType().Name}'.");
        }
    }

    private void EnsureOpen()
    {
        if (Status != ListStatus.Open)
            throw new ListClosedException(Id);
    }

    private ListItem FindItem(ItemId itemId) =>
        _items.FirstOrDefault(item => item.Id == itemId) ?? throw new ItemNotFoundException(itemId);
}
