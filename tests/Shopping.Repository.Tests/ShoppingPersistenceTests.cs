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
        async Task<bool> OpenAsync()
        {
            await using var request = NewRequest();
            try
            {
                await new OpenMyListHandler(Lists(request), Uow(request), Clock)
                    .HandleAsync(new OpenMyListCommand(_alice));
                return true;
            }
            catch (ConcurrencyConflictException)
            {
                return false;
            }
        }

        var results = await Task.WhenAll(OpenAsync(), OpenAsync());

        Assert.Contains(true, results);
        Assert.Contains(false, results);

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
