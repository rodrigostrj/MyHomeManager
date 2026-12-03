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
    private readonly HouseholdId _household = HouseholdId.New();
    private readonly MemberId _alice = MemberId.New();

    private AddItemHandler AddItem => new(_store, _store, _time);
    private RemoveItemHandler RemoveItem => new(_store, _store, _time);
    private MarkItemAsBoughtHandler MarkBought => new(_store, _store, _time);
    private UndoItemBoughtHandler UndoBought => new(_store, _store, _time);

    private ShoppingList OpenList() =>
        _store.ListsOf(_household).Single(list => list.Status == ListStatus.Open);

    [Fact]
    public async Task AddItem_FirstUseOfHousehold_OpensListOneAndAddsItem()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "  Milk ", null, _alice));

        var list = OpenList();
        Assert.Equal(1, list.Number);
        var item = Assert.Single(list.Items);
        Assert.Equal("Milk", item.Name.Value);
        Assert.Equal(Quantity.One, item.Quantity);
    }

    [Fact]
    public async Task AddItem_WithQuantity_UsesGivenQuantity()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Eggs", 12, _alice));

        Assert.Equal(new Quantity(12), Assert.Single(OpenList().Items).Quantity);
    }

    [Fact]
    public async Task AddItem_InvalidName_ThrowsAndPersistsNothing()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            AddItem.HandleAsync(new AddItemCommand(_household, "   ", null, _alice)));

        Assert.Equal(0, _store.CommitCount);
        Assert.Empty(_store.ListsOf(_household));
    }

    [Fact]
    public async Task AddItem_InvalidQuantity_ThrowsAndPersistsNothing()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            AddItem.HandleAsync(new AddItemCommand(_household, "Milk", 0, _alice)));

        Assert.Equal(0, _store.CommitCount);
    }

    [Fact]
    public async Task RemoveItem_PendingItem_RemovesFromOpenList()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Milk", null, _alice));
        var milk = OpenList().Items.Single().Id;

        await RemoveItem.HandleAsync(new RemoveItemCommand(_household, milk, _alice));

        Assert.Empty(OpenList().Items);
    }

    [Fact]
    public async Task MarkBoughtThenUndo_RoundTripsItemStatus()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Milk", null, _alice));
        var milk = OpenList().Items.Single().Id;

        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(_household, milk, _alice));
        Assert.Equal(ItemStatus.Bought, OpenList().Items.Single().Status);

        await UndoBought.HandleAsync(new UndoItemBoughtCommand(_household, milk, _alice));
        Assert.Equal(ItemStatus.Pending, OpenList().Items.Single().Status);
    }

    [Fact]
    public async Task Commands_OnlyAffectTheHouseholdsOwnList()
    {
        var otherHousehold = HouseholdId.New();
        await AddItem.HandleAsync(new AddItemCommand(otherHousehold, "Milk", null, _alice));
        var otherMilk = _store.ListsOf(otherHousehold).Single().Items.Single().Id;

        await Assert.ThrowsAsync<ItemNotFoundException>(() =>
            RemoveItem.HandleAsync(new RemoveItemCommand(_household, otherMilk, _alice)));
    }
}
