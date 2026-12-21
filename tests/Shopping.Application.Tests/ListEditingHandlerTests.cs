using Shopping.Application.Commands;
using Shopping.Application.Queries;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Tests;

public class ListEditingHandlerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryShoppingStore _store = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly UserId _alice = UserId.FromEmail("alice@example.com");
    private readonly UserId _bob = UserId.FromEmail("bob@example.com");
    private readonly UserId _stranger = UserId.FromEmail("stranger@example.com");

    private RenameListHandler Rename => new(_store, _store, _time);
    private EditItemHandler EditItem => new(_store, _store, _time);
    private AddItemHandler AddItem => new(_store, _store, _time);
    private MarkItemAsBoughtHandler MarkBought => new(_store, _store, _time);
    private CloseShoppingListHandler Close => new(_store, _store, _time);
    private ShareListHandler Share => new(_store, _store, _time);
    private GetListHandler Get => new(_store);
    private GetHistoryHandler History => new(_store);

    private async Task<ShoppingListId> OpenListAsync(UserId owner) =>
        await new OpenMyListHandler(_store, _store, _time).HandleAsync(new OpenMyListCommand(owner));

    private async Task<ItemId> ItemIdAsync(ShoppingListId listId, string name)
    {
        var list = await Get.HandleAsync(new GetListQuery(listId, _alice));
        return new ItemId(list.Items.Single(item => item.Name == name).ItemId);
    }

    // ---- Rename ----

    [Fact]
    public async Task NewList_IsNamedMyList()
    {
        var listId = await OpenListAsync(_alice);

        var list = await Get.HandleAsync(new GetListQuery(listId, _alice));

        Assert.Equal("My List", list.Name);
    }

    [Fact]
    public async Task Rename_IsVisibleToTheOwnerAndSharedUsers()
    {
        var listId = await OpenListAsync(_alice);
        await Share.HandleAsync(new ShareListCommand(listId, _alice, _bob));

        await Rename.HandleAsync(new RenameListCommand(listId, _alice, "  Weekly shop "));

        Assert.Equal("Weekly shop", (await Get.HandleAsync(new GetListQuery(listId, _alice))).Name);
        Assert.Equal("Weekly shop", (await Get.HandleAsync(new GetListQuery(listId, _bob))).Name);
    }

    [Fact]
    public async Task Rename_ByStranger_IsRejectedAndNothingChanges()
    {
        var listId = await OpenListAsync(_alice);
        var commits = _store.CommitCount;

        await Assert.ThrowsAsync<NotAListMemberException>(
            async () => { await Rename.HandleAsync(new RenameListCommand(listId, _stranger, "Mine")); });

        Assert.Equal(commits, _store.CommitCount);
        Assert.Equal("My List", (await Get.HandleAsync(new GetListQuery(listId, _alice))).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rename_WithEmptyName_IsRejected(string name)
    {
        var listId = await OpenListAsync(_alice);

        await Assert.ThrowsAsync<ArgumentException>(
            async () => { await Rename.HandleAsync(new RenameListCommand(listId, _alice, name)); });
    }

    [Fact]
    public async Task Close_CarriesTheNameOverToTheNextList()
    {
        var listId = await OpenListAsync(_alice);
        await Rename.HandleAsync(new RenameListCommand(listId, _alice, "Weekly shop"));
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, await ItemIdAsync(listId, "Milk"), _alice));

        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null));

        var next = await new GetCurrentListHandler(_store).HandleAsync(new GetCurrentListQuery(_alice));
        Assert.NotNull(next);
        Assert.Equal(2, next.Number);
        Assert.Equal("Weekly shop", next.Name);
    }

    // ---- EditItem ----

    [Fact]
    public async Task EditItem_ChangesNameAndQuantity()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", 1));
        var itemId = await ItemIdAsync(listId, "Milk");

        await EditItem.HandleAsync(new EditItemCommand(listId, itemId, _alice, "Oat milk", 3));

        var item = Assert.Single((await Get.HandleAsync(new GetListQuery(listId, _alice))).Items);
        Assert.Equal(itemId.Value, item.ItemId);
        Assert.Equal("Oat milk", item.Name);
        Assert.Equal(3, item.Quantity);
    }

    [Fact]
    public async Task EditItem_QuantityOnly_KeepsTheName()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Eggs", 6));

        await EditItem.HandleAsync(new EditItemCommand(listId, await ItemIdAsync(listId, "Eggs"), _alice, null, 12));

        var item = Assert.Single((await Get.HandleAsync(new GetListQuery(listId, _alice))).Items);
        Assert.Equal("Eggs", item.Name);
        Assert.Equal(12, item.Quantity);
    }

    [Fact]
    public async Task EditItem_WithNeitherNameNorQuantity_IsRejected()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Eggs", null));

        await Assert.ThrowsAsync<ArgumentException>(
            async () => { await EditItem.HandleAsync(new EditItemCommand(listId, await ItemIdAsync(listId, "Eggs"), _alice, null, null)); });
    }

    [Fact]
    public async Task EditItem_WithQuantityOutOfRange_IsRejected()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Eggs", null));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            async () => { await EditItem.HandleAsync(new EditItemCommand(listId, await ItemIdAsync(listId, "Eggs"), _alice, null, 0)); });
    }

    [Fact]
    public async Task EditItem_ToANameAnotherPendingItemHas_IsRejected()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Bread", null));

        await Assert.ThrowsAsync<DuplicateItemNameException>(
            async () => { await EditItem.HandleAsync(new EditItemCommand(listId, await ItemIdAsync(listId, "Bread"), _alice, "milk", null)); });
    }

    [Fact]
    public async Task EditItem_OfBoughtItem_IsRejected()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        var itemId = await ItemIdAsync(listId, "Milk");
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, itemId, _alice));

        await Assert.ThrowsAsync<ItemNotPendingException>(
            async () => { await EditItem.HandleAsync(new EditItemCommand(listId, itemId, _alice, null, 2)); });
    }

    [Fact]
    public async Task EditItem_ByStranger_IsRejected()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));

        await Assert.ThrowsAsync<NotAListMemberException>(
            async () => { await EditItem.HandleAsync(new EditItemCommand(listId, await ItemIdAsync(listId, "Milk"), _stranger, null, 2)); });
    }

    [Fact]
    public async Task EditItem_OnClosedList_IsRejected()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, await ItemIdAsync(listId, "Milk"), _alice));
        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null));

        await Assert.ThrowsAsync<ListClosedException>(
            async () => { await EditItem.HandleAsync(new EditItemCommand(listId, await ItemIdAsync(listId, "Milk"), _alice, null, 2)); });
    }

    // ---- History ----

    [Fact]
    public async Task History_ContainsClosedListsOnly_NewestFirst()
    {
        var first = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(first, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(first, await ItemIdAsync(first, "Milk"), _alice));
        _time.Now = _time.Now.AddDays(1);
        await Close.HandleAsync(new CloseShoppingListCommand(first, _alice, "Corner Market"));

        var second = await new GetCurrentListHandler(_store).HandleAsync(new GetCurrentListQuery(_alice));
        Assert.NotNull(second);
        await AddItem.HandleAsync(new AddItemCommand(new ShoppingListId(second.ListId), _alice, "Bread", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(
            new ShoppingListId(second.ListId), await ItemIdAsync(new ShoppingListId(second.ListId), "Bread"), _alice));
        _time.Now = _time.Now.AddDays(1);
        await Close.HandleAsync(new CloseShoppingListCommand(new ShoppingListId(second.ListId), _alice, null));

        var history = await History.HandleAsync(new GetHistoryQuery(_alice));

        Assert.Equal([2, 1], history.Select(list => list.Number));
        Assert.All(history, list => Assert.Equal("Closed", list.Status));
        Assert.Equal("Corner Market", history.Single(list => list.Number == 1).Store);
        Assert.NotNull(history[0].ClosedAt);
        Assert.DoesNotContain(history, list => list.Status == "Open");
    }

    [Fact]
    public async Task History_IncludesClosedListsSharedWithTheUser()
    {
        var listId = await OpenListAsync(_alice);
        await Share.HandleAsync(new ShareListCommand(listId, _alice, _bob));
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, await ItemIdAsync(listId, "Milk"), _alice));
        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null));

        var history = await History.HandleAsync(new GetHistoryQuery(_bob));

        Assert.Equal(listId.Value, Assert.Single(history).ListId);
    }

    [Fact]
    public async Task History_OfAUserWithNoClosedLists_IsEmpty()
    {
        await OpenListAsync(_alice);

        Assert.Empty(await History.HandleAsync(new GetHistoryQuery(_alice)));
    }

    [Fact]
    public async Task History_DoesNotShowListsTheUserWasNeverPartOf()
    {
        var listId = await OpenListAsync(_alice);
        await AddItem.HandleAsync(new AddItemCommand(listId, _alice, "Milk", null));
        await MarkBought.HandleAsync(new MarkItemAsBoughtCommand(listId, await ItemIdAsync(listId, "Milk"), _alice));
        await Close.HandleAsync(new CloseShoppingListCommand(listId, _alice, null));

        Assert.Empty(await History.HandleAsync(new GetHistoryQuery(_stranger)));
    }
}
