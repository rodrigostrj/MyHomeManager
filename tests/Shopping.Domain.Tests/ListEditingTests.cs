using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.Tests;

public class ListEditingTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    private static readonly UserId Owner = UserId.FromEmail("owner@example.com");
    private static readonly UserId Friend = UserId.FromEmail("friend@example.com");
    private static readonly UserId Stranger = UserId.FromEmail("stranger@example.com");

    private static ItemName Name(string value) => ItemName.Create(value);

    private static ShoppingList NewList(params UserId[] sharedWith) =>
        ShoppingList.Open(Owner, 1, [], sharedWith, At);

    private static ShoppingList WithItem(string name, int quantity = 1)
    {
        var list = NewList();
        list.AddItem(Name(name), Owner, At, new Quantity(quantity));
        return list;
    }

    private static ItemId ItemNamed(ShoppingList list, string name) =>
        list.Items.Single(item => item.Name == Name(name)).Id;

    /// <summary>Buys the only item and closes the list, returning the replayed closed list.</summary>
    private static ShoppingList Closed(ShoppingList list)
    {
        list.MarkAsBought(list.Items.Single().Id, Owner, At);
        list.Close(null, Owner, At);
        return ShoppingList.Replay(list.UncommittedEvents);
    }

    // ---- ListName ----

    [Fact]
    public void ListName_TrimsTheValue()
    {
        Assert.Equal("Weekly shop", new ListName("  Weekly shop ").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ListName_RejectsEmptyNames(string value)
    {
        Assert.Throws<ArgumentException>(() => new ListName(value));
    }

    [Fact]
    public void ListName_RejectsNamesLongerThanTheMaximum()
    {
        Assert.Throws<ArgumentException>(() => new ListName(new string('x', ListName.MaxLength + 1)));
        Assert.Equal(ListName.MaxLength, new ListName(new string('x', ListName.MaxLength)).Value.Length);
    }

    [Fact]
    public void NewList_IsNamedMyList()
    {
        Assert.Equal("My List", NewList().Name.Value);
    }

    [Fact]
    public void Open_WithName_UsesThatName()
    {
        var list = ShoppingList.Open(Owner, 1, [], [], At, new ListName("Party"));

        Assert.Equal("Party", list.Name.Value);
    }

    [Fact]
    public void Replay_OfAListRecordedBeforeNamesExisted_GivesTheDefaultName()
    {
        var opened = new ShoppingListOpened(ShoppingListId.New(), Owner, 1, [], [], At, Name: null);

        var list = ShoppingList.Replay([opened]);

        Assert.Equal(ListName.DefaultValue, list.Name.Value);
    }

    // ---- Rename ----

    [Fact]
    public void Rename_ChangesTheNameAndRaisesListRenamed()
    {
        var list = NewList();

        list.Rename(new ListName("Weekly shop"), Owner, At);

        Assert.Equal("Weekly shop", list.Name.Value);
        var @event = Assert.IsType<ListRenamed>(Assert.Single(list.UncommittedEvents.Skip(1)));
        Assert.Equal("Weekly shop", @event.Name.Value);
        Assert.Equal(Owner, @event.By);
    }

    [Fact]
    public void Rename_ToTheSameName_RaisesNoEvent()
    {
        var list = NewList();
        var before = list.UncommittedEvents.Count;

        list.Rename(ListName.Default, Owner, At);

        Assert.Equal(before, list.UncommittedEvents.Count);
    }

    [Fact]
    public void Rename_ByShared_IsAllowed()
    {
        var list = NewList(Friend);

        list.Rename(new ListName("Friend's pick"), Friend, At);

        Assert.Equal("Friend's pick", list.Name.Value);
    }

    [Fact]
    public void Rename_ByStranger_IsRejected()
    {
        var list = NewList();

        Assert.Throws<NotAListMemberException>(() => list.Rename(new ListName("Mine now"), Stranger, At));
    }

    [Fact]
    public void Rename_OfClosedList_IsRejected()
    {
        var list = Closed(WithItem("Milk"));

        Assert.Throws<ListClosedException>(() => list.Rename(new ListName("Too late"), Owner, At));
    }

    [Fact]
    public void Replay_RebuildsTheLatestName()
    {
        var list = NewList();
        list.Rename(new ListName("First"), Owner, At);
        list.Rename(new ListName("Second"), Owner, At);

        var replayed = ShoppingList.Replay(list.UncommittedEvents);

        Assert.Equal("Second", replayed.Name.Value);
    }

    // ---- EditItem ----

    [Fact]
    public void EditItem_ChangesNameAndQuantity()
    {
        var list = WithItem("Milk", 1);
        var itemId = ItemNamed(list, "Milk");

        list.EditItem(itemId, Name("Oat milk"), new Quantity(3), Owner, At);

        var item = Assert.Single(list.Items);
        Assert.Equal("Oat milk", item.Name.Value);
        Assert.Equal(new Quantity(3), item.Quantity);
        Assert.Equal(itemId, item.Id);
    }

    [Fact]
    public void EditItem_ChangesOnlyTheQuantity_WhenNameIsOmitted()
    {
        var list = WithItem("Eggs", 6);

        list.EditItem(ItemNamed(list, "Eggs"), null, new Quantity(12), Owner, At);

        var item = Assert.Single(list.Items);
        Assert.Equal("Eggs", item.Name.Value);
        Assert.Equal(new Quantity(12), item.Quantity);
    }

    [Fact]
    public void EditItem_ChangesOnlyTheName_WhenQuantityIsOmitted()
    {
        var list = WithItem("Bread", 2);

        list.EditItem(ItemNamed(list, "Bread"), Name("Sourdough"), null, Owner, At);

        var item = Assert.Single(list.Items);
        Assert.Equal("Sourdough", item.Name.Value);
        Assert.Equal(new Quantity(2), item.Quantity);
    }

    [Fact]
    public void EditItem_ReplacesTheQuantity_InsteadOfAddingToIt()
    {
        var list = WithItem("Eggs", 4);

        list.EditItem(ItemNamed(list, "Eggs"), null, new Quantity(2), Owner, At);

        Assert.Equal(new Quantity(2), Assert.Single(list.Items).Quantity);
    }

    [Fact]
    public void EditItem_WithNoChange_RaisesNoEvent()
    {
        var list = WithItem("Milk", 1);
        var before = list.UncommittedEvents.Count;

        list.EditItem(ItemNamed(list, "Milk"), Name("milk"), new Quantity(1), Owner, At);

        Assert.Equal(before, list.UncommittedEvents.Count);
    }

    [Fact]
    public void EditItem_NameChangeThatMatchesAnotherPendingItem_IsRejected()
    {
        var list = WithItem("Milk");
        list.AddItem(Name("Bread"), Owner, At);

        var ex = Assert.Throws<DuplicateItemNameException>(
            () => list.EditItem(ItemNamed(list, "Bread"), Name("MILK"), null, Owner, At));

        Assert.Contains("already pending", ex.Message);
        Assert.Equal(2, list.Items.Count);
    }

    [Fact]
    public void EditItem_ToTheSameNameWithDifferentCase_IsNotADuplicate()
    {
        var list = WithItem("Cafe", 1);

        list.EditItem(ItemNamed(list, "Cafe"), Name("Café"), new Quantity(2), Owner, At);

        var item = Assert.Single(list.Items);
        Assert.Equal("Café", item.Name.Value);
        Assert.Equal(new Quantity(2), item.Quantity);
    }

    [Fact]
    public void EditItem_OfBoughtItem_IsRejected()
    {
        var list = WithItem("Milk");
        var itemId = ItemNamed(list, "Milk");
        list.MarkAsBought(itemId, Owner, At);

        Assert.Throws<ItemNotPendingException>(() => list.EditItem(itemId, Name("Oat milk"), null, Owner, At));
    }

    [Fact]
    public void EditItem_OfUnknownItem_IsRejected()
    {
        var list = WithItem("Milk");

        Assert.Throws<ItemNotFoundException>(() => list.EditItem(ItemId.New(), null, new Quantity(2), Owner, At));
    }

    [Fact]
    public void EditItem_ByStranger_IsRejected()
    {
        var list = WithItem("Milk");

        Assert.Throws<NotAListMemberException>(
            () => list.EditItem(ItemNamed(list, "Milk"), null, new Quantity(2), Stranger, At));
    }

    [Fact]
    public void EditItem_ByShared_IsAllowed()
    {
        var list = NewList(Friend);
        list.AddItem(Name("Milk"), Friend, At);

        list.EditItem(ItemNamed(list, "Milk"), null, new Quantity(5), Friend, At);

        Assert.Equal(new Quantity(5), Assert.Single(list.Items).Quantity);
    }

    [Fact]
    public void EditItem_OfClosedList_IsRejected()
    {
        var list = Closed(WithItem("Milk"));

        Assert.Throws<ListClosedException>(
            () => list.EditItem(ItemNamed(list, "Milk"), null, new Quantity(2), Owner, At));
    }

    [Fact]
    public void EditedItemName_IsMatchedByLaterAdds()
    {
        var list = WithItem("Milk", 1);
        list.EditItem(ItemNamed(list, "Milk"), Name("Oat milk"), null, Owner, At);

        list.AddItem(Name("oat milk"), Owner, At);

        // It merges into the renamed item, not a new line.
        Assert.Equal(2, Assert.Single(list.Items).Quantity.Value);
    }

    [Fact]
    public void Replay_RebuildsEditedItems()
    {
        var list = WithItem("Milk", 1);
        list.EditItem(ItemNamed(list, "Milk"), Name("Oat milk"), new Quantity(4), Owner, At);

        var replayed = ShoppingList.Replay(list.UncommittedEvents);

        var item = Assert.Single(replayed.Items);
        Assert.Equal("Oat milk", item.Name.Value);
        Assert.Equal(new Quantity(4), item.Quantity);
    }
}
