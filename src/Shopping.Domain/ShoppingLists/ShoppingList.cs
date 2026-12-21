using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.ShoppingLists;

/// <summary>
/// One shopping cycle (usually one trip to the store), owned by one user and optionally shared with others.
/// The aggregate root and the consistency boundary for its items. Event-sourced: commands raise events,
/// and state is derived by applying them.
/// </summary>
public sealed class ShoppingList
{
    private readonly List<ListItem> _items = [];
    private readonly List<UserId> _sharedWith = [];
    private readonly List<IDomainEvent> _uncommittedEvents = [];

    private ShoppingList()
    {
    }

    public ShoppingListId Id { get; private set; }

    public UserId OwnerId { get; private set; }

    public int Number { get; private set; }

    public ListName Name { get; private set; }

    public ListStatus Status { get; private set; }

    public DateTimeOffset OpenedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public Store? Store { get; private set; }

    public IReadOnlyList<ListItem> Items => _items;

    /// <summary>Users other than the owner who can use this list. They can add, buy, remove and close, but not share.</summary>
    public IReadOnlyList<UserId> SharedWith => _sharedWith;

    public IEnumerable<ListItem> PendingItems => _items.Where(item => item.Status == ItemStatus.Pending);

    public IEnumerable<ListItem> BoughtItems => _items.Where(item => item.Status == ItemStatus.Bought);

    public IReadOnlyList<IDomainEvent> UncommittedEvents => _uncommittedEvents;

    public bool CanAccess(UserId user) => user == OwnerId || _sharedWith.Contains(user);

    /// <summary>Opens list number <paramref name="number"/> for an owner, with carried-over items and sharing.</summary>
    public static ShoppingList Open(
        UserId owner,
        int number,
        IEnumerable<CarriedOverItem> carriedOverItems,
        IEnumerable<UserId> sharedWith,
        DateTimeOffset at,
        ListName? name = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentNullException.ThrowIfNull(carriedOverItems);
        ArgumentNullException.ThrowIfNull(sharedWith);

        var list = new ShoppingList();
        list.Raise(new ShoppingListOpened(
            ShoppingListId.New(),
            owner,
            number,
            carriedOverItems.ToList(),
            sharedWith.Where(user => user != owner).Distinct().ToList(),
            at,
            name ?? ListName.Default));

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
        UserId by,
        DateTimeOffset at,
        Quantity? quantity = null,
        IItemAdditionPolicy? policy = null)
    {
        EnsureCanAccess(by);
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

    /// <summary>
    /// Changes the item's name and/or quantity. Only pending items can be edited, like removing them.
    /// The name must not match another pending item, because that would be two lines for one product.
    /// Omitted values stay as they are, and an edit that changes nothing raises no event.
    /// </summary>
    public void EditItem(ItemId itemId, ItemName? name, Quantity? quantity, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
        EnsureOpen();

        var item = FindItem(itemId);

        if (item.Status != ItemStatus.Pending)
            throw new ItemNotPendingException(itemId);

        var newName = name ?? item.Name;
        var newQuantity = quantity ?? item.Quantity;

        if (newName == item.Name && newQuantity == item.Quantity)
            return;

        if (newName != item.Name && PendingItems.Any(other => other.Id != itemId && other.Name == newName))
            throw new DuplicateItemNameException(newName);

        Raise(new ItemEdited(Id, itemId, newName, newQuantity, by, at));
    }

    /// <summary>Changes the list's name. Any member can do it while the list is open. Same name changes nothing.</summary>
    public void Rename(ListName name, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
        EnsureOpen();

        if (name == Name)
            return;

        Raise(new ListRenamed(Id, name, by, at));
    }

    public void RemoveItem(ItemId itemId, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
        EnsureOpen();

        var item = FindItem(itemId);

        if (item.Status != ItemStatus.Pending)
            throw new ItemNotPendingException(itemId);

        Raise(new ItemRemoved(Id, itemId, by, at));
    }

    public void MarkAsBought(ItemId itemId, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
        EnsureOpen();

        var item = FindItem(itemId);

        if (item.Status != ItemStatus.Pending)
            throw new ItemNotPendingException(itemId);

        Raise(new ItemMarkedAsBought(Id, itemId, by, at));
    }

    public void UndoBought(ItemId itemId, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
        EnsureOpen();

        var item = FindItem(itemId);

        if (item.Status != ItemStatus.Bought)
            throw new ItemNotBoughtException(itemId);

        Raise(new ItemBoughtUndone(Id, itemId, by, at));
    }

    /// <summary>Gives another user access to this list. Only the owner can do it. Sharing twice changes nothing.</summary>
    public void Share(UserId target, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
        EnsureOwner(by);
        EnsureOpen();

        if (target == OwnerId)
            throw new ArgumentException("The owner already has access to the list.", nameof(target));

        if (_sharedWith.Contains(target))
            return;

        Raise(new ListShared(Id, target, by, at));
    }

    /// <summary>Removes a user's access to this list. Only the owner can do it. Unsharing a non-member changes nothing.</summary>
    public void Unshare(UserId target, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
        EnsureOwner(by);
        EnsureOpen();

        if (!_sharedWith.Contains(target))
            return;

        Raise(new ListUnshared(Id, target, by, at));
    }

    /// <summary>
    /// Closes the list. At least one item must be bought. Pending items become carried over
    /// and must be moved to the next list by the caller, in the same transaction.
    /// </summary>
    public void Close(Store? store, UserId by, DateTimeOffset at)
    {
        EnsureCanAccess(by);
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
                OwnerId = opened.OwnerId;
                Number = opened.Number;
                // Lists recorded before names existed have no name, so they get the default.
                Name = opened.Name ?? ListName.Default;
                Status = ListStatus.Open;
                OpenedAt = opened.At;
                _sharedWith.AddRange(opened.SharedWith);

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

            case ItemEdited edited:
                FindItem(edited.ItemId).Edit(edited.Name, edited.Quantity);
                break;

            case ListRenamed renamed:
                Name = renamed.Name;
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

            case ListShared shared:
                _sharedWith.Add(shared.SharedWith);
                break;

            case ListUnshared unshared:
                _sharedWith.Remove(unshared.RemovedUser);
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

    private void EnsureCanAccess(UserId user)
    {
        if (!CanAccess(user))
            throw new NotAListMemberException(Id);
    }

    private void EnsureOwner(UserId user)
    {
        if (user != OwnerId)
            throw new OnlyOwnerException(Id);
    }

    private void EnsureOpen()
    {
        if (Status != ListStatus.Open)
            throw new ListClosedException(Id);
    }

    private ListItem FindItem(ItemId itemId) =>
        _items.FirstOrDefault(item => item.Id == itemId) ?? throw new ItemNotFoundException(itemId);
}
