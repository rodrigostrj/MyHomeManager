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
    private readonly UserId _alice = UserId.FromEmail("alice@example.com");
    private readonly UserId _bob = UserId.FromEmail("bob@example.com");

    private AddItemHandler AddItem => new(_store, _store, _time);
    private MarkItemAsBoughtHandler MarkBought => new(_store, _store, _time);
    private CloseShoppingListHandler Close => new(_store, _store, _time);

    private async Task<ShoppingListId> OpenListAsync(UserId owner) =>
        await new OpenMyListHandler(_store, _store, _time).HandleAsync(new OpenMyListCommand(owner));

    private ItemId IdOf(ShoppingListId listId, string name) =>
        _store.ListsOf(_alice).Single(list => list.Id == listId).Items
            .Single(item => item.Name == ItemName.Create(name)).Id;

    [Fact]
    public async Task Close_ClosesListAndOpensNextWithPendingItemsCarriedOver()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Detergent", 2));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, IdOf(listId, "Milk"), _alice));

        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, "Corner Market"));

        var lists = _store.ListsOf(_alice);
        Assert.Equal(2, lists.Count);

        var closed = lists[0];
        Assert.Equal(ListStatus.Closed, closed.Status);
        Assert.Equal("Corner Market", closed.Store?.Name);

        var next = lists[1];
        Assert.Equal(ListStatus.Open, next.Status);
        Assert.Equal(2, next.Number);

        var carried = Assert.Single(next.Items);
        Assert.Equal(ItemName.Create("Detergent"), carried.Name);
        Assert.Equal(new Quantity(2), carried.Quantity);
        Assert.Equal(closed.Id, carried.CarriedOverFrom);
        Assert.Equal(_alice, carried.AddedBy);
    }

    [Fact]
    public async Task Close_CarriesSharingOverToTheNextList()
    {
        var listId = await OpenListAsync(_alice);
        await new ShareListHandler(_store, _store, _time).HandleAsync(new ShareListCommand(listId, _alice, _bob));
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, IdOf(listId, "Milk"), _alice));

        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null));

        var next = _store.ListsOf(_alice).Single(list => list.Status == ListStatus.Open);
        Assert.Equal([_bob], next.SharedWith);
    }

    [Fact]
    public async Task Close_CommitsCloseAndOpenTogether_LeavingExactlyOneOpenList()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, IdOf(listId, "Milk"), _alice));
        var commitsBefore = _store.CommitCount;

        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null));

        Assert.Equal(commitsBefore + 1, _store.CommitCount);
        var open = _store.ListsOf(_alice).Where(list => list.Status == ListStatus.Open).ToList();
        Assert.Single(open);
        Assert.Equal(2, open[0].Number);
    }

    [Fact]
    public async Task Close_WithNothingBought_ThrowsAndChangesNothing()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        var commitsBefore = _store.CommitCount;

        await Assert.ThrowsAsync<NothingBoughtException>(() =>
            Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null)));

        Assert.Equal(commitsBefore, _store.CommitCount);
        var list = Assert.Single(_store.ListsOf(_alice));
        Assert.Equal(ListStatus.Open, list.Status);
        Assert.Equal(1, list.Number);
    }

    [Fact]
    public async Task Close_ByUserWithoutAccess_ThrowsAndChangesNothing()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, IdOf(listId, "Milk"), _alice));

        await Assert.ThrowsAsync<NotAListMemberException>(() =>
            Close.HandleAsync(new CloseShoppingListCommand(listId, _bob, null)));

        Assert.Single(_store.ListsOf(_alice));
    }

    [Fact]
    public async Task Close_WithBlankStore_RecordsNoStore()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, IdOf(listId, "Milk"), _alice));

        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, "   "));

        Assert.Null(_store.ListsOf(_alice)[0].Store);
    }

    [Fact]
    public async Task Close_NumbersEachNextListAfterThePreviousOne()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, IdOf(listId, "Milk"), _alice));
        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null));

        var secondId = _store.ListsOf(_alice).Single(list => list.Number == 2).Id;
        await AddItem.HandleAsync(new AddItemCommand(secondId, _alice, "Bread", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(secondId, IdOf(secondId, "Bread"), _alice));
        await Close.HandleAsync(new CloseShoppingListCommand(secondId, _alice, null));

        Assert.Equal([1, 2, 3], _store.ListsOf(_alice).Select(list => list.Number));
    }
}
