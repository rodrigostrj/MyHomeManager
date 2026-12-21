using Marten;
using Microsoft.Extensions.DependencyInjection;
using Shopping.Application.Commands;
using Shopping.Application.Ports;
using Shopping.Application.Queries;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Repository.Tests;

[Collection(PostgresCollection.Name)]
public class ShoppingPersistenceTests(PostgresFixture postgres)
{
    private static readonly TimeProvider Clock = TimeProvider.System;

    private readonly UserId _alice = UserId.FromEmail($"alice-{Guid.NewGuid()}@example.com");
    private readonly UserId _bob = UserId.FromEmail($"bob-{Guid.NewGuid()}@example.com");

    /// <summary>A "request": its own scope, session and unit of work, like the API uses.</summary>
    private AsyncServiceScope NewRequest() => postgres.Services.CreateAsyncScope();

    [Fact]
    public async Task OpenThenAddItem_ThenReadCurrentList_RoundTripsNameAndQuantity()
    {
        ShoppingListId listId;
        await using (var request = NewRequest())
        {
            listId = await new OpenMyListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new OpenMyListCommand(_alice));
            await new AddItemHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new AddItemCommand(listId, _alice, "Café", 2));
        }

        await using var read = NewRequest();
        var current = await new GetCurrentListHandler(Lists(read)).HandleAsync(new GetCurrentListQuery(_alice));

        Assert.NotNull(current);
        Assert.Equal(listId.Value, current.ListId);
        Assert.Equal(1, current.Number);
        var item = Assert.Single(current.Items);
        Assert.Equal("Café", item.Name);
        Assert.Equal(2, item.Quantity);
        Assert.Equal("Pending", item.Status);
    }

    [Fact]
    public async Task CurrentListOfUserWithNoList_IsNull()
    {
        await using var read = NewRequest();

        Assert.Null(await new GetCurrentListHandler(Lists(read)).HandleAsync(new GetCurrentListQuery(_alice)));
    }

    [Fact]
    public async Task CloseList_PersistsClosedListAndOpensNextWithPendingItemsCarriedOver()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", null), ("Detergent", 2));
        await BuyAsync(listId, "Milk", _alice);

        await using (var request = NewRequest())
        {
            await new CloseShoppingListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new CloseShoppingListCommand(listId, _alice, "Corner Market"));
        }

        await using var read = NewRequest();
        var current = await new GetCurrentListHandler(Lists(read)).HandleAsync(new GetCurrentListQuery(_alice));
        Assert.NotNull(current);
        Assert.Equal(2, current.Number);
        var carried = Assert.Single(current.Items);
        Assert.Equal("Detergent", carried.Name);
        Assert.Equal(2, carried.Quantity);

        // The closed list keeps its history in its own stream.
        var session = read.ServiceProvider.GetRequiredService<IDocumentSession>();
        var closedStream = await session.Events.FetchStreamAsync(listId.Value);
        var closed = Assert.IsType<ShoppingListClosed>(closedStream[^1].Data);
        Assert.Equal("Corner Market", closed.Store?.Name);
        Assert.Single(closed.BoughtItemIds);
        Assert.Single(closed.CarriedOverItemIds);
    }

    [Fact]
    public async Task ConcurrentFirstOpen_ForSameUser_LeavesExactlyOneOpenList()
    {
        // Whether the two requests overlap is timing. If they do, one conflicts; if not, the second
        // returns the list the first created. Either way the owner must end with exactly one open list.
        async Task<ShoppingListId?> OpenAsync()
        {
            await using var request = NewRequest();
            try
            {
                return await new OpenMyListHandler(Lists(request), Uow(request), Clock)
                    .HandleAsync(new OpenMyListCommand(_alice));
            }
            catch (ConcurrencyConflictException)
            {
                return null;
            }
        }

        var results = await Task.WhenAll(OpenAsync(), OpenAsync());

        Assert.Contains(results, id => id is not null);
        Assert.Single(results.Where(id => id is not null).Distinct());

        await using var read = NewRequest();
        var lists = await Lists(read).FindAccessibleOpenListsAsync(_alice, CancellationToken.None);
        Assert.Single(lists);
    }

    [Fact]
    public async Task ConflictingWritesToSameList_SecondCommitIsRejected()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", null));

        await using var first = NewRequest();
        await using var second = NewRequest();
        var firstLists = Lists(first);
        var secondLists = Lists(second);

        // Both requests load the same version of the list before either commits.
        var listForFirst = await firstLists.GetAsync(listId, CancellationToken.None);
        var listForSecond = await secondLists.GetAsync(listId, CancellationToken.None);
        Assert.NotNull(listForFirst);
        Assert.NotNull(listForSecond);

        listForFirst.AddItem(ItemName.Create("Bread"), _alice, Clock.GetUtcNow());
        await firstLists.SaveAsync(listForFirst, CancellationToken.None);
        await Uow(first).CommitAsync(CancellationToken.None);

        listForSecond.AddItem(ItemName.Create("Eggs"), _alice, Clock.GetUtcNow());
        await secondLists.SaveAsync(listForSecond, CancellationToken.None);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => Uow(second).CommitAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Share_PersistsAccessForTheSharedUser()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", null));

        await using (var request = NewRequest())
        {
            await new ShareListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new ShareListCommand(listId, _alice, _bob));
        }

        await using var read = NewRequest();
        var accessible = await new GetAccessibleListsHandler(Lists(read)).HandleAsync(new GetAccessibleListsQuery(_bob));
        Assert.Equal([listId.Value], accessible.Select(list => list.ListId));

        var shared = await new GetListHandler(Lists(read)).HandleAsync(new GetListQuery(listId, _bob));
        Assert.Contains(_bob.Value, shared.SharedWith);
        Assert.Single(shared.Items);
    }

    [Fact]
    public async Task Unshare_RemovesAccessForTheUser()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", null));
        await using (var request = NewRequest())
        {
            await new ShareListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new ShareListCommand(listId, _alice, _bob));
        }

        await using (var request = NewRequest())
        {
            await new UnshareListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new UnshareListCommand(listId, _alice, _bob));
        }

        await using var read = NewRequest();
        Assert.Empty(await new GetAccessibleListsHandler(Lists(read)).HandleAsync(new GetAccessibleListsQuery(_bob)));
    }

    [Fact]
    public async Task CloseList_RemovesSharedAccessToTheClosedList_AndKeepsItForTheNextOne()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", null));
        await using (var request = NewRequest())
        {
            await new ShareListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new ShareListCommand(listId, _alice, _bob));
        }
        await BuyAsync(listId, "Milk", _alice);

        await using (var request = NewRequest())
        {
            await new CloseShoppingListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new CloseShoppingListCommand(listId, _alice, null));
        }

        await using var read = NewRequest();
        var bobLists = await new GetAccessibleListsHandler(Lists(read)).HandleAsync(new GetAccessibleListsQuery(_bob));
        var next = Assert.Single(bobLists);
        Assert.Equal(2, next.Number);
        Assert.NotEqual(listId.Value, next.ListId);
    }

    [Fact]
    public async Task Rename_PersistsTheNewName_AndTheNextListInheritsIt()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", null));
        await using (var request = NewRequest())
        {
            await new RenameListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new RenameListCommand(listId, _alice, "Weekly shop"));
        }
        await BuyAsync(listId, "Milk", _alice);
        await using (var request = NewRequest())
        {
            await new CloseShoppingListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new CloseShoppingListCommand(listId, _alice, null));
        }

        await using var read = NewRequest();
        var current = await new GetCurrentListHandler(Lists(read)).HandleAsync(new GetCurrentListQuery(_alice));
        var closed = await new GetListHandler(Lists(read)).HandleAsync(new GetListQuery(listId, _alice));

        Assert.NotNull(current);
        Assert.Equal("Weekly shop", current.Name);
        Assert.Equal("Weekly shop", closed.Name);
    }

    [Fact]
    public async Task EditItem_PersistsNewNameAndQuantity()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", 1));
        var itemId = await ItemIdAsync(listId, "Milk");

        await using (var request = NewRequest())
        {
            await new EditItemHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new EditItemCommand(listId, itemId, _alice, "Oat milk", 3));
        }

        await using var read = NewRequest();
        var current = await new GetCurrentListHandler(Lists(read)).HandleAsync(new GetCurrentListQuery(_alice));
        var item = Assert.Single(current!.Items);
        Assert.Equal(itemId.Value, item.ItemId);
        Assert.Equal("Oat milk", item.Name);
        Assert.Equal(3, item.Quantity);
    }

    [Fact]
    public async Task EditItem_ThenAdd_MergesIntoTheEditedItem_AfterReplay()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", 1));
        await using (var request = NewRequest())
        {
            await new EditItemHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new EditItemCommand(listId, await ItemIdAsync(listId, "Milk"), _alice, "Oat milk", null));
        }
        await using (var request = NewRequest())
        {
            await new AddItemHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new AddItemCommand(listId, _alice, "OAT MILK", 2));
        }

        await using var read = NewRequest();
        var current = await new GetCurrentListHandler(Lists(read)).HandleAsync(new GetCurrentListQuery(_alice));
        var item = Assert.Single(current!.Items);
        Assert.Equal("Oat milk", item.Name);
        Assert.Equal(3, item.Quantity);
    }

    [Fact]
    public async Task History_ShowsClosedListsToTheOwnerAndSharedUsers_NewestFirst()
    {
        var listId = await OpenWithItemsAsync(_alice, ("Milk", null));
        await using (var request = NewRequest())
        {
            await new ShareListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new ShareListCommand(listId, _alice, _bob));
        }
        await BuyAsync(listId, "Milk", _alice);
        await using (var request = NewRequest())
        {
            await new CloseShoppingListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new CloseShoppingListCommand(listId, _alice, "Corner Market"));
        }
        // Milk was bought on the first list, so the next one starts empty and needs its own purchase.
        var nextId = new ShoppingListId((await CurrentAsync(_alice))!.ListId);
        await using (var request = NewRequest())
        {
            await new AddItemHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new AddItemCommand(nextId, _alice, "Bread", null));
        }
        await BuyAsync(nextId, "Bread", _alice);
        await using (var request = NewRequest())
        {
            await new CloseShoppingListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new CloseShoppingListCommand(nextId, _alice, null));
        }

        await using var read = NewRequest();
        var aliceHistory = await new GetHistoryHandler(Lists(read)).HandleAsync(new GetHistoryQuery(_alice));
        var bobHistory = await new GetHistoryHandler(Lists(read)).HandleAsync(new GetHistoryQuery(_bob));

        Assert.Equal([2, 1], aliceHistory.Select(list => list.Number));
        Assert.Equal("Closed", aliceHistory[0].Status);
        Assert.Equal("Corner Market", aliceHistory[1].Store);
        Assert.NotNull(aliceHistory[0].ClosedAt);

        // Sharing carries over to the next list, so Bob was a member of both when they closed.
        Assert.Equal([2, 1], bobHistory.Select(list => list.Number));
        Assert.Contains(bobHistory, list => list.ListId == listId.Value);
    }

    [Fact]
    public async Task History_DoesNotIncludeOpenLists()
    {
        await OpenWithItemsAsync(_alice, ("Milk", null));

        await using var read = NewRequest();
        Assert.Empty(await new GetHistoryHandler(Lists(read)).HandleAsync(new GetHistoryQuery(_alice)));
    }

    private async Task<ListResult?> CurrentAsync(UserId owner)
    {
        await using var read = NewRequest();
        return await new GetCurrentListHandler(Lists(read)).HandleAsync(new GetCurrentListQuery(owner));
    }

    private async Task<ItemId> ItemIdAsync(ShoppingListId listId, string name)
    {
        await using var read = NewRequest();
        var list = await Lists(read).GetAsync(listId, CancellationToken.None);
        return list!.Items.Single(i => i.Name == ItemName.Create(name)).Id;
    }

    /// <summary>Opens the user's list and adds the given items. Returns the list id.</summary>
    private async Task<ShoppingListId> OpenWithItemsAsync(UserId owner, params (string Name, int? Quantity)[] items)
    {
        ShoppingListId listId;

        await using (var request = NewRequest())
        {
            listId = await new OpenMyListHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new OpenMyListCommand(owner));
        }

        foreach (var (name, quantity) in items)
        {
            await using var request = NewRequest();
            await new AddItemHandler(Lists(request), Uow(request), Clock)
                .HandleAsync(new AddItemCommand(listId, owner, name, quantity));
        }

        return listId;
    }

    private async Task BuyAsync(ShoppingListId listId, string name, UserId by)
    {
        await using var read = NewRequest();
        var list = await Lists(read).GetAsync(listId, CancellationToken.None);
        var item = list!.Items.Single(i => i.Name == ItemName.Create(name));

        await using var request = NewRequest();
        await new MarkItemAsBoughtHandler(Lists(request), Uow(request), Clock)
            .HandleAsync(new MarkItemAsBoughtCommand(listId, item.Id, by));
    }

    private static IShoppingListRepository Lists(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IShoppingListRepository>();

    private static IUnitOfWork Uow(AsyncServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
}
