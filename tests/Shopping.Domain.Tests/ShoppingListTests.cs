using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.Tests;

public class ShoppingListTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    private static readonly UserId Owner = UserId.FromEmail("owner@example.com");
    private static readonly UserId Friend = UserId.FromEmail("friend@example.com");
    private static readonly UserId Stranger = UserId.FromEmail("stranger@example.com");

    private static ShoppingList NewList() => ShoppingList.Open(Owner, 1, [], [], At);

    private static ItemName Name(string value) => ItemName.Create(value);

    private static ItemId ItemNamed(ShoppingList list, string name) =>
        list.Items.Single(item => item.Name == Name(name)).Id;

    // ---- Open ----

    [Fact]
    public void Open_CreatesOpenListOwnedByUser_WithCarriedOverItems()
    {
        var previousListId = ShoppingListId.New();
        var carried = new CarriedOverItem(ItemId.New(), Name("Detergent"), new Quantity(2), Owner, previousListId);

        var list = ShoppingList.Open(Owner, 2, [carried], [], At);

        Assert.Equal(ListStatus.Open, list.Status);
        Assert.Equal(2, list.Number);
        Assert.Equal(Owner, list.OwnerId);

        var item = Assert.Single(list.Items);
        Assert.Equal(new Quantity(2), item.Quantity);
        Assert.Equal(previousListId, item.CarriedOverFrom);
    }

    [Fact]
    public void Open_RaisesShoppingListOpened()
    {
        var list = NewList();

        var @event = Assert.IsType<ShoppingListOpened>(Assert.Single(list.UncommittedEvents));
        Assert.Equal(list.Id, @event.ListId);
        Assert.Equal(Owner, @event.OwnerId);
        Assert.Equal(At, @event.At);
    }

    [Fact]
    public void Open_RejectsListNumberBelowOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ShoppingList.Open(Owner, 0, [], [], At));
    }

    [Fact]
    public void Open_WithSharedUsers_KeepsThemButNotTheOwner()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend, Owner, Friend], At);

        Assert.Equal([Friend], list.SharedWith);
    }

    // ---- Access ----

    [Fact]
    public void CanAccess_OwnerAndSharedUsersOnly()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);

        Assert.True(list.CanAccess(Owner));
        Assert.True(list.CanAccess(Friend));
        Assert.False(list.CanAccess(Stranger));
    }

    [Fact]
    public void AddItem_ByStranger_Throws()
    {
        var list = NewList();

        Assert.Throws<NotAListMemberException>(() => list.AddItem(Name("Milk"), Stranger, At));
    }

    // ---- AddItem ----

    [Fact]
    public void AddItem_NewName_AddsPendingItemWithQuantityOne()
    {
        var list = NewList();

        list.AddItem(Name("Milk"), Owner, At);

        var item = Assert.Single(list.Items);
        Assert.Equal("Milk", item.Name.Value);
        Assert.Equal(Quantity.One, item.Quantity);
        Assert.Equal(ItemStatus.Pending, item.Status);
        Assert.Equal(Owner, item.AddedBy);
        Assert.Null(item.CarriedOverFrom);
        Assert.IsType<ItemAdded>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void AddItem_SamePendingName_IncreasesQuantityInsteadOfAddingItem()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);

        list.AddItem(Name("milk"), Owner, At, new Quantity(2));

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
        list.AddItem(Name("Café"), Owner, At);

        list.AddItem(Name("CAFE"), Owner, At);

        Assert.Single(list.Items);
        Assert.Equal(new Quantity(2), list.Items[0].Quantity);
    }

    [Fact]
    public void AddItem_SameNameWhileBought_AddsNewPendingItem()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);
        list.AddItem(Name("Milk"), Owner, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Owner, At);

        list.AddItem(Name("Milk"), Friend, At);

        Assert.Equal(2, list.Items.Count);
        Assert.Single(list.PendingItems);
        Assert.Single(list.BoughtItems);
    }

    [Fact]
    public void AddItem_WhenListIsClosed_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Owner, At);
        list.Close(null, Owner, At);

        Assert.Throws<ListClosedException>(() => list.AddItem(Name("Bread"), Owner, At));
    }

    [Fact]
    public void AddItem_WhenPolicyRejects_ThrowsAndRaisesNoEvent()
    {
        var list = NewList();
        var eventsBefore = list.UncommittedEvents.Count;

        Assert.Throws<ItemAdditionRejectedException>(() =>
            list.AddItem(Name("Milk"), Owner, At, policy: new RejectingPolicy()));

        Assert.Equal(eventsBefore, list.UncommittedEvents.Count);
        Assert.Empty(list.Items);
    }

    // ---- RemoveItem / MarkAsBought / UndoBought ----

    [Fact]
    public void RemoveItem_PendingItem_RemovesIt()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);

        list.RemoveItem(ItemNamed(list, "Milk"), Owner, At);

        Assert.Empty(list.Items);
        Assert.IsType<ItemRemoved>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void RemoveItem_BoughtItem_ThrowsUntilPurchaseIsUndone()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);
        var milk = ItemNamed(list, "Milk");
        list.MarkAsBought(milk, Owner, At);

        Assert.Throws<ItemNotPendingException>(() => list.RemoveItem(milk, Owner, At));
    }

    [Fact]
    public void RemoveItem_UnknownItem_Throws()
    {
        var list = NewList();

        Assert.Throws<ItemNotFoundException>(() => list.RemoveItem(ItemId.New(), Owner, At));
    }

    [Fact]
    public void MarkAsBought_PendingItem_BecomesBoughtAndRecordsBuyer()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);
        list.AddItem(Name("Milk"), Owner, At);

        list.MarkAsBought(ItemNamed(list, "Milk"), Friend, At);

        var item = Assert.Single(list.Items);
        Assert.Equal(ItemStatus.Bought, item.Status);
        Assert.Equal(Friend, item.BoughtBy);
    }

    [Fact]
    public void MarkAsBought_AlreadyBought_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);
        var milk = ItemNamed(list, "Milk");
        list.MarkAsBought(milk, Owner, At);

        Assert.Throws<ItemNotPendingException>(() => list.MarkAsBought(milk, Owner, At));
    }

    [Fact]
    public void UndoBought_BoughtItem_ReturnsToPendingAndClearsBuyer()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);
        var milk = ItemNamed(list, "Milk");
        list.MarkAsBought(milk, Owner, At);

        list.UndoBought(milk, Owner, At);

        var item = Assert.Single(list.Items);
        Assert.Equal(ItemStatus.Pending, item.Status);
        Assert.Null(item.BoughtBy);
    }

    [Fact]
    public void UndoBought_PendingItem_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);

        Assert.Throws<ItemNotBoughtException>(() => list.UndoBought(ItemNamed(list, "Milk"), Owner, At));
    }

    // ---- Sharing ----

    [Fact]
    public void Share_ByOwner_GivesAccessAndRaisesListShared()
    {
        var list = NewList();

        list.Share(Friend, Owner, At);

        Assert.True(list.CanAccess(Friend));
        Assert.Equal([Friend], list.SharedWith);
        Assert.IsType<ListShared>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void Share_ByMember_IsRejectedBecauseOnlyTheOwnerShares()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);

        Assert.Throws<OnlyOwnerException>(() => list.Share(Stranger, Friend, At));
    }

    [Fact]
    public void Share_ByStranger_IsRejectedAsNoAccess()
    {
        var list = NewList();

        Assert.Throws<NotAListMemberException>(() => list.Share(Friend, Stranger, At));
    }

    [Fact]
    public void Share_WithOwnerItself_Throws()
    {
        var list = NewList();

        Assert.Throws<ArgumentException>(() => list.Share(Owner, Owner, At));
    }

    [Fact]
    public void Share_TwiceWithSameUser_RaisesOnlyOneEvent()
    {
        var list = NewList();
        list.Share(Friend, Owner, At);
        var eventsBefore = list.UncommittedEvents.Count;

        list.Share(Friend, Owner, At);

        Assert.Equal(eventsBefore, list.UncommittedEvents.Count);
    }

    [Fact]
    public void Unshare_ByOwner_RemovesAccess()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);

        list.Unshare(Friend, Owner, At);

        Assert.False(list.CanAccess(Friend));
        Assert.Empty(list.SharedWith);
        Assert.IsType<ListUnshared>(list.UncommittedEvents.Last());
    }

    [Fact]
    public void Unshare_ByMember_IsRejected()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);

        Assert.Throws<OnlyOwnerException>(() => list.Unshare(Friend, Friend, At));
    }

    [Fact]
    public void SharedMember_CanAddBuyAndClose()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);

        list.AddItem(Name("Milk"), Friend, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Friend, At);
        list.Close(null, Friend, At);

        Assert.Equal(ListStatus.Closed, list.Status);
    }

    [Fact]
    public void Unshared_UserLosesAccessToTheList()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);
        list.AddItem(Name("Milk"), Friend, At);
        list.Unshare(Friend, Owner, At);

        Assert.Throws<NotAListMemberException>(() => list.AddItem(Name("Bread"), Friend, At));
    }

    // ---- Close ----

    [Fact]
    public void Close_WithNothingBought_ThrowsAndListStaysOpen()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);

        var exception = Assert.Throws<NothingBoughtException>(() => list.Close(null, Owner, At));

        Assert.Equal("Nothing has been bought yet. A list cannot be closed empty.", exception.Message);
        Assert.Equal(ListStatus.Open, list.Status);
    }

    [Fact]
    public void Close_WithBoughtItems_ClosesAndRecordsStoreAndItemIds()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);
        list.AddItem(Name("Milk"), Owner, At);
        list.AddItem(Name("Bread"), Owner, At);
        var milk = ItemNamed(list, "Milk");
        var bread = ItemNamed(list, "Bread");
        list.MarkAsBought(milk, Owner, At);
        var closeAt = At.AddHours(1);

        list.Close(new Store("Corner Market"), Friend, closeAt);

        Assert.Equal(ListStatus.Closed, list.Status);
        Assert.Equal(closeAt, list.ClosedAt);
        Assert.Equal("Corner Market", list.Store?.Name);

        var @event = Assert.IsType<ShoppingListClosed>(list.UncommittedEvents.Last());
        Assert.Equal(new[] { milk }, @event.BoughtItemIds);
        Assert.Equal(new[] { bread }, @event.CarriedOverItemIds);
        Assert.Equal(Friend, @event.ClosedBy);
    }

    [Fact]
    public void Close_AlreadyClosed_Throws()
    {
        var list = NewList();
        list.AddItem(Name("Milk"), Owner, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Owner, At);
        list.Close(null, Owner, At);

        Assert.Throws<ListClosedException>(() => list.Close(null, Owner, At));
    }

    // ---- Replay ----

    [Fact]
    public void Replay_RebuildsSameStateFromEvents_WithoutUncommittedEvents()
    {
        var list = ShoppingList.Open(Owner, 1, [], [Friend], At);
        list.AddItem(Name("Milk"), Owner, At, new Quantity(2));
        list.AddItem(Name("Bread"), Friend, At);
        list.MarkAsBought(ItemNamed(list, "Milk"), Owner, At);
        list.Close(new Store("Corner Market"), Owner, At);

        var replayed = ShoppingList.Replay(list.UncommittedEvents);

        Assert.Equal(list.Id, replayed.Id);
        Assert.Equal(Owner, replayed.OwnerId);
        Assert.Equal([Friend], replayed.SharedWith);
        Assert.Equal(ListStatus.Closed, replayed.Status);
        Assert.Equal("Corner Market", replayed.Store?.Name);
        Assert.Equal(list.Items.Count, replayed.Items.Count);
        Assert.Equal(new Quantity(2), replayed.Items.Single(i => i.Name == Name("Milk")).Quantity);
        Assert.Equal(ItemStatus.Bought, replayed.Items.Single(i => i.Name == Name("Milk")).Status);
        Assert.Empty(replayed.UncommittedEvents);
    }

    private sealed class RejectingPolicy : IItemAdditionPolicy
    {
        public bool CanAdd(ShoppingList list, ItemName name, Quantity quantity, UserId requestedBy) => false;
    }
}
