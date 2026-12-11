using Shopping.Application.Commands;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Tests;

public class ItemHandlerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryShoppingStore _store = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly UserId _alice = UserId.FromEmail("alice@example.com");
    private readonly UserId _bob = UserId.FromEmail("bob@example.com");
    private readonly UserId _stranger = UserId.FromEmail("stranger@example.com");

    private AddItemHandler AddItem => new(_store, _store, _time);
    private RemoveItemHandler RemoveItem => new(_store, _store, _time);
    private MarkItemAsBoughtHandler MarkBought => new(_store, _store, _time);
    private UndoItemBoughtHandler UndoBought => new(_store, _store, _time);

    private async Task<ShoppingListId> OpenListAsync(UserId owner) =>
        await new OpenMyListHandler(_store, _store, _time).HandleAsync(new OpenMyListCommand(owner));

    private ShoppingList ListOf(ShoppingListId listId) =>
        _store.ListsOf(_alice).Concat(_store.ListsOf(_bob)).Single(list => list.Id == listId);

    [Fact]
    public async Task AddItem_AddsPendingItemWithTrimmedName()
    {
        var listId = await OpenListAsync(_alice);

        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "  Milk ", null));

        var item = Assert.Single(ListOf(listId).Items);
        Assert.Equal("Milk", item.Name.Value);
        Assert.Equal(Quantity.One, item.Quantity);
    }

    [Fact]
    public async Task AddItem_WithQuantity_UsesGivenQuantity()
    {
        var listId = await OpenListAsync(_alice);

        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Eggs", 12));

        Assert.Equal(new Quantity(12), Assert.Single(ListOf(listId).Items).Quantity);
    }

    [Fact]
    public async Task AddItem_InvalidName_ThrowsAndPersistsNothing()
    {
        var listId = await OpenListAsync(_alice);
        var commitsBefore = _store.CommitCount;

        await Assert.ThrowsAsync<ArgumentException>(() =>
            AddItem.HandleAsync(new AddItemCommand(listId, _alice, "   ", null)));

        Assert.Equal(commitsBefore, _store.CommitCount);
        Assert.Empty(ListOf(listId).Items);
    }

    [Fact]
    public async Task AddItem_InvalidQuantity_ThrowsAndPersistsNothing()
    {
        var listId = await OpenListAsync(_alice);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", 0)));

        Assert.Empty(ListOf(listId).Items);
    }

    [Fact]
    public async Task AddItem_ToUnknownList_ThrowsListNotFound()
    {
        await Assert.ThrowsAsync<ListNotFoundException>(() =>
            AddItem.HandleAsync(new AddItemCommand(ShoppingListId.New(), _alice, "Milk", null)));
    }

    [Fact]
    public async Task AddItem_ByUserWithoutAccess_ThrowsAndPersistsNothing()
    {
        var listId = await OpenListAsync(_alice);

        await Assert.ThrowsAsync<NotAListMemberException>(() =>
            AddItem.HandleAsync(new AddItemCommand(listId, _stranger, "Milk", null)));

        Assert.Empty(ListOf(listId).Items);
    }

    [Fact]
    public async Task RemoveItem_PendingItem_RemovesFromList()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        var milk = ListOf(listId).Items.Single().Id;

        await RemoveItem.HandleAsync(new RemoveItemCommand(listId, milk, _alice));

        Assert.Empty(ListOf(listId).Items);
    }

    [Fact]
    public async Task MarkBoughtThenUndo_RoundTripsItemStatus()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        var milk = ListOf(listId).Items.Single().Id;

        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, milk, _alice));
        Assert.Equal(ItemStatus.Bought, ListOf(listId).Items.Single().Status);

        await UndoBought.HandleAsync(new UndoItemBoughtCommand(listId, milk, _alice));
        Assert.Equal(ItemStatus.Pending, ListOf(listId).Items.Single().Status);
    }

    [Fact]
    public async Task SharedMember_CanAddItemsToTheSharedList()
    {
        var listId = await OpenListAsync(_alice);
        await new ShareListHandler(_store, _store, _time)
            .HandleAsync(new ShareListCommand(listId, _alice, _bob));

        await AddItem.HandleAsync(new AddItemCommand(listId, _bob, "Bread", null));

        var item = Assert.Single(ListOf(listId).Items);
        Assert.Equal(_bob, item.AddedBy);
    }
}
