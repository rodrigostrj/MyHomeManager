using Shopping.Application.Commands;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Tests;

public class CloseShoppingListHandlerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryShoppingStore _store = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly HouseholdId _household = HouseholdId.New();
    private readonly MemberId _alice = MemberId.New();
    private readonly MemberId _bob = MemberId.New();

    private AddItemHandler AddItem => new(_store, _store, _time);
    private MarkItemAsBoughtHandler MarkBought => new(_store, _store, _time);
    private CloseShoppingListHandler Close => new(_store, _store, _time);

    private ItemId IdOf(int listNumber, string name) =>
        _store.ListsOf(_household).Single(list => list.Number == listNumber).Items
            .Single(item => item.Name == ItemName.Create(name)).Id;

    [Fact]
    public async Task Close_ClosesCurrentListAndOpensNextWithPendingItemsCarriedOver()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Milk", null, _alice));
        await AddItem.HandleAsync(new AddItemCommand(_household, "Detergent", 2, _alice));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(_household, IdOf(1, "Milk"), _alice));

        await Close.HandleAsync(new CloseShoppingListCommand(_household, "Corner Market", _bob));

        var lists = _store.ListsOf(_household);
        Assert.Equal(2, lists.Count);

        var closed = lists[0];
        Assert.Equal(ListStatus.Closed, closed.Status);
        Assert.Equal("Corner Market", closed.Store?.Name);

        var next = lists[1];
        Assert.Equal(ListStatus.Open, next.Status);
        Assert.Equal(2, next.Number);

        // Milk was bought, so it stays behind. Detergent is carried over with its quantity.
        var carried = Assert.Single(next.Items);
        Assert.Equal(ItemName.Create("Detergent"), carried.Name);
        Assert.Equal(new Quantity(2), carried.Quantity);
        Assert.Equal(closed.Id, carried.CarriedOverFrom);
        Assert.Equal(_alice, carried.AddedBy);
    }

    [Fact]
    public async Task Close_CommitsCloseAndOpenTogether_LeavingExactlyOneOpenList()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Milk", null, _alice));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(_household, IdOf(1, "Milk"), _alice));
        var commitsBefore = _store.CommitCount;

        await Close.HandleAsync(new CloseShoppingListCommand(_household, null, _alice));

        Assert.Equal(commitsBefore + 1, _store.CommitCount);
        var open = _store.ListsOf(_household).Where(list => list.Status == ListStatus.Open).ToList();
        Assert.Single(open);
        Assert.Equal(2, open[0].Number);
    }

    [Fact]
    public async Task Close_WithNothingBought_ThrowsAndChangesNothing()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Milk", null, _alice));
        var commitsBefore = _store.CommitCount;

        await Assert.ThrowsAsync<NothingBoughtException>(() =>
            Close.HandleAsync(new CloseShoppingListCommand(_household, null, _alice)));

        Assert.Equal(commitsBefore, _store.CommitCount);
        var list = Assert.Single(_store.ListsOf(_household));
        Assert.Equal(ListStatus.Open, list.Status);
        Assert.Equal(1, list.Number);
    }

    [Fact]
    public async Task Close_WithBlankStore_RecordsNoStore()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Milk", null, _alice));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(_household, IdOf(1, "Milk"), _alice));

        await Close.HandleAsync(new CloseShoppingListCommand(_household, "   ", _alice));

        Assert.Null(_store.ListsOf(_household)[0].Store);
    }

    [Fact]
    public async Task Close_NumbersTheNextListAfterTheClosedOne()
    {
        await AddItem.HandleAsync(new AddItemCommand(_household, "Milk", null, _alice));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(_household, IdOf(1, "Milk"), _alice));
        await Close.HandleAsync(new CloseShoppingListCommand(_household, null, _alice));
        await AddItem.HandleAsync(new AddItemCommand(_household, "Bread", null, _alice));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(_household, IdOf(2, "Bread"), _alice));

        await Close.HandleAsync(new CloseShoppingListCommand(_household, null, _alice));

        Assert.Equal([1, 2, 3], _store.ListsOf(_household).Select(list => list.Number));
    }
}
