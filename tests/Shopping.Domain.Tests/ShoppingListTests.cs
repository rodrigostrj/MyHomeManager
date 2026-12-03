using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.Tests;

public class ShoppingListTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    private static readonly HouseholdId Household = HouseholdId.New();
    private static readonly MemberId Alice = MemberId.New();
    private static readonly MemberId Bob = MemberId.New();

    private static ShoppingList NewList() => ShoppingList.Open(Household, 1, [], At);

    private static ItemName Name(string value) => ItemName.Create(value);

    private static ItemId ItemNamed(ShoppingList list, string name) =>
        list.Items.Single(item => item.Name == Name(name)).Id;

    // ---- Open ----

    [Fact]
    public void Open_CreatesOpenListWithCarriedOverItems()
    {
        var previousListId = ShoppingListId.New();
        var carried = new CarriedOverItem(ItemId.New(), Name("Detergent"), new Quantity(2), Alice, previousListId);

        var list = ShoppingList.Open(Household, 2, [carried], At);

        Assert.Equal(ListStatus.Open, list.Status);
        Assert.Equal(2, list.Number);
        Assert.Equal(Household, list.HouseholdId);

        var item = Assert.Single(list.Items);
        Assert.Equal(ItemStatus.Pending, item.Status);
        Assert.Equal(new Quantity(2), item.Quantity);
        Assert.Equal(previousListId, item.CarriedOverFrom);
    }

    [Fact]
    public void Open_RaisesShoppingListOpened()
    {
        var list = NewList();

        var @event = Assert.IsType<ShoppingListOpened>(Assert.Single(list.UncommittedEvents));
        Assert.Equal(list.Id, @event.ListId);
        Assert.Equal(At, @event.At);
    }

    [Fact]
    public void Open_RejectsListNumberBelowOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ShoppingList.Open(Household, 0, [], At));
    }

    // ---- AddItem ----

    [Fact]
    public void AddItem_NewName_AddsPendingItemWithQuantityOne()
    {
        var list = NewList();

        list.AddItem(Name("Milk"), Alice, At);

        var item = Assert.Single(list.Items);
        Assert.Equal("Milk", item.Name.Value);
        Assert.Equal(Quantity.One, item.Quantity);
        Assert.Equal(ItemStatus.Pending, item.Status);
        Assert.Equal(Alice, item.AddedBy);
        Assert.Null(item.CarriedOverFrom);
        Assert.IsType<ItemAdded>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void AddItem_SamePendingName_IncreasesQuantityInsteadOfAddingItem()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);

        list.AddItem(Name("milk"), Bob, At, new Quantity(2));

        var item = Assert.Single(list.Items);
        Assert.Equal(new Quantity(3), item.Quantity);
        var @event = Assert.IsType<ItemQuantityIncreased>(list.UncommittedEvents.Last());
        Assert.Equal(new Quantity(2), @event.Added);
        Assert.Equal(new Quantity(3), @event.NewQuantity);
    }

    [Fact]
    public void AddItem_SameNameWithAccentsOrCase_IsTreatedAsSameItem()
    {
        var list = NewList();
        list.AddItem(Name("Café"), Alice, At);

        list.AddItem(Name("CAFE"), Alice, At);

        Assert.Single(list.Items);
        Assert.Equal(new Quantity(2), list.Items[0].Quantity);
    }

    [Fact]
    public void AddItem_SameNameWhileBought_AddsNewPendingItem()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Alice, At);

        list.AddItem(Name("Milk"), Bob, At);

        Assert.Equal(2, list.Items.Count);
        Assert.Single(list.PendingItems);
        Assert.Single(list.BoughtItems);
        Assert.Equal(Bob, list.PendingItems.Single().AddedBy);
    }

    [Fact]
    public void AddItem_WhenListIsClosed_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Alice, At);
        list.Close(null, Alice, At);

        Assert.Throws<ListClosedException>(() => list.AddItem(Name("Bread"), Alice, At));
    }

    [Fact]
    public void AddItem_WhenPolicyRejects_ThrowsAndRaisesNoEvent()
    {
        var list = NewList();
        var policy = new RejectingPolicy();
        var eventsBefore = list.UncommittedEvents.Count;

        Assert.Throws<ItemAdditionRejectedException>(() => list.AddItem(Name("Milk"), Alice, At, policy: policy));

        Assert.Equal(eventsBefore, list.UncommittedEvents.Count);
        Assert.Empty(list.Items);
    }

    // ---- RemoveItem ----

    [Fact]
    public void RemoveItem_PendingItem_RemovesIt()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);

        list.RemoveItem(ItemNamed(list, "Milk"), Alice, At);

        Assert.Empty(list.Items);
        Assert.IsType<ItemRemoved>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void RemoveItem_BoughtItem_ThrowsUntilPurchaseIsUndone()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        var milk = ItemNamed(list, "Milk");
        list.MarkAsBought(milk, Alice, At);

        Assert.Throws<ItemNotPendingException>(() => list.RemoveItem(milk, Alice, At));
    }

    [Fact]
    public void RemoveItem_UnknownItem_Throws()
    {
        var list = NewList();

        Assert.Throws<ItemNotFoundException>(() => list.RemoveItem(ItemId.New(), Alice, At));
    }

    // ---- MarkAsBought / UndoBought ----

    [Fact]
    public void MarkAsBought_PendingItem_BecomesBoughtAndRecordsBuyer()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);

        list.MarkAsBought(ItemNamed(list, "Milk"), Bob, At);

        var item = Assert.Single(list.Items);
        Assert.Equal(ItemStatus.Bought, item.Status);
        Assert.Equal(Bob, item.BoughtBy);
        Assert.IsType<ItemMarkedAsBought>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void MarkAsBought_AlreadyBought_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        var milk = ItemNamed(list, "Milk");
        list.MarkAsBought(milk, Alice, At);

        Assert.Throws<ItemNotPendingException>(() => list.MarkAsBought(milk, Alice, At));
    }

    [Fact]
    public void UndoBought_BoughtItem_ReturnsToPendingAndClearsBuyer()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        var milk = ItemNamed(list, "Milk");
        list.MarkAsBought(milk, Alice, At);

        list.UndoBought(milk, Alice, At);

        var item = Assert.Single(list.Items);
        Assert.Equal(ItemStatus.Pending, item.Status);
        Assert.Null(item.BoughtBy);
        Assert.IsType<ItemBoughtUndone>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void UndoBought_PendingItem_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);

        Assert.Throws<ItemNotBoughtException>(() => list.UndoBought(ItemNamed(list, "Milk"), Alice, At));
    }

    // ---- Close ----

    [Fact]
    public void Close_WithNothingBought_ThrowsAndListStaysOpen()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);

        var exception = Assert.Throws<NothingBoughtException>(() => list.Close(null, Alice, At));

        Assert.Equal("Nothing has been bought yet. A list cannot be closed empty.", exception.Message);
        Assert.Equal(ListStatus.Open, list.Status);
    }

    [Fact]
    public void Close_WithBoughtItems_ClosesAndRecordsStoreAndItemIds()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        list.AddItem(Name("Bread"), Alice, At);
        var milk = ItemNamed(list, "Milk");
        var bread = ItemNamed(list, "Bread");
        list.MarkAsBought(milk, Alice, At);
        var closeAt = At.AddHours(1);

        list.Close(new Store("Corner Market"), Bob, closeAt);

        Assert.Equal(ListStatus.Closed, list.Status);
        Assert.Equal(closeAt, list.ClosedAt);
        Assert.Equal("Corner Market", list.Store?.Name);

        var @event = Assert.IsType<ShoppingListClosed>(list.UncommittedEvents.Last());
        Assert.Equal(new[] { milk }, @event.BoughtItemIds);
        Assert.Equal(new[] { bread }, @event.CarriedOverItemIds);
        Assert.Equal(Bob, @event.ClosedBy);
    }

    [Fact]
    public void Close_WithoutStore_LeavesStoreEmpty()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Alice, At);

        list.Close(null, Alice, At);

        Assert.Null(list.Store);
    }

    [Fact]
    public void Close_AlreadyClosed_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Alice, At);
        list.Close(null, Alice, At);

        Assert.Throws<ListClosedException>(() => list.Close(null, Alice, At));
    }

    [Fact]
    public void RemoveItem_WhenListIsClosed_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At);
        var milk = ItemNamed(list, "Milk");
        list.MarkAsBought(milk, Alice, At);
        list.Close(null, Alice, At);

        Assert.Throws<ListClosedException>(() => list.RemoveItem(milk, Alice, At));
    }

    // ---- Replay ----

    [Fact]
    public void Replay_RebuildsSameStateFromEvents_WithoutUncommittedEvents()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Alice, At, new Quantity(2));
        list.AddItem(Name("Bread"), Bob, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Alice, At);
        list.Close(new Store("Corner Market"), Alice, At);

        var replayed = ShoppingList.Replay(list.UncommittedEvents);

        Assert.Equal(list.Id, replayed.Id);
        Assert.Equal(ListStatus.Closed, replayed.Status);
        Assert.Equal("Corner Market", replayed.Store?.Name);
        Assert.Equal(list.Items.Count, replayed.Items.Count);
        Assert.Equal(new Quantity(2), replayed.Items.Single(i => i.Name == Name("Milk")).Quantity);
        Assert.Equal(ItemStatus.Bought, replayed.Items.Single(i => i.Name == Name("Milk")).Status);
        Assert.Empty(replayed.UncommittedEvents);
    }

    private sealed class RejectingPolicy : IItemAdditionPolicy
    {
        public bool CanAdd(ShoppingList list, ItemName name, Quantity quantity, MemberId requestedBy) => false;
    }
}
