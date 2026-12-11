using Shopping.Application.Commands;
using Shopping.Application.Queries;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Tests;

public class OwnershipHandlerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryShoppingStore _store = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly UserId _alice = UserId.FromEmail("alice@example.com");
    private readonly UserId _bob = UserId.FromEmail("bob@example.com");
    private readonly UserId _carol = UserId.FromEmail("carol@example.com");

    private OpenMyListHandler OpenMyList => new(_store, _store, _time);
    private ShareListHandler Share => new(_store, _store, _time);
    private UnshareListHandler Unshare => new(_store, _store, _time);
    private GetListHandler GetList => new(_store);
    private GetCurrentListHandler GetCurrent => new(_store);
    private GetAccessibleListsHandler GetAccessible => new(_store);

    [Fact]
    public async Task OpenMyList_TwiceReturnsTheSameOpenList()
    {
        var first = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));
        var second = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));

        Assert.Equal(first, second);
        Assert.Single(_store.ListsOf(_alice));
    }

    [Fact]
    public async Task OpenMyList_NewOwner_GetsListNumberOne()
    {
        var listId = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));

        var list = await GetList.HandleAsync(new GetListQuery(listId, _alice));
        Assert.Equal(1, list.Number);
        Assert.Equal(_alice.Value, list.OwnerId);
    }

    [Fact]
    public async Task Share_ByOwner_LetsSharedUserSeeTheList()
    {
        var listId = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));

        await Share.HandleAsync(new ShareListCommand(listId, _alice, _bob));

        var list = await GetList.HandleAsync(new GetListQuery(listId, _bob));
        Assert.Contains(_bob.Value, list.SharedWith);
        var accessible = await GetAccessible.HandleAsync(new GetAccessibleListsQuery(_bob));
        Assert.Single(accessible);
        Assert.Equal(listId.Value, accessible[0].ListId);
    }

    [Fact]
    public async Task Share_ByMember_IsRejected()
    {
        var listId = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));
        await Share.HandleAsync(new ShareListCommand(listId, _alice, _bob));

        await Assert.ThrowsAsync<OnlyOwnerException>(() =>
            Share.HandleAsync(new ShareListCommand(listId, _bob, _carol)));
    }

    [Fact]
    public async Task Unshare_RemovesTheListFromTheUsersAccessibleLists()
    {
        var listId = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));
        await Share.HandleAsync(new ShareListCommand(listId, _alice, _bob));

        await Unshare.HandleAsync(new UnshareListCommand(listId, _alice, _bob));

        Assert.Empty(await GetAccessible.HandleAsync(new GetAccessibleListsQuery(_bob)));
        await Assert.ThrowsAsync<NotAListMemberException>(() =>
            GetList.HandleAsync(new GetListQuery(listId, _bob)));
    }

    [Fact]
    public async Task GetList_ByStranger_IsRejected()
    {
        var listId = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));

        await Assert.ThrowsAsync<NotAListMemberException>(() =>
            GetList.HandleAsync(new GetListQuery(listId, _carol)));
    }

    [Fact]
    public async Task GetList_UnknownId_ThrowsListNotFound()
    {
        await Assert.ThrowsAsync<ListNotFoundException>(() =>
            GetList.HandleAsync(new GetListQuery(ShoppingListId.New(), _alice)));
    }

    [Fact]
    public async Task GetCurrent_ForOwnerWithNoList_ReturnsNull()
    {
        Assert.Null(await GetCurrent.HandleAsync(new GetCurrentListQuery(_alice)));
    }

    [Fact]
    public async Task GetCurrent_ReturnsOwnersOpenListOnly()
    {
        var listId = await OpenMyList.HandleAsync(new OpenMyListCommand(_alice));
        await Share.HandleAsync(new ShareListCommand(listId, _alice, _bob));

        var ownList = await GetCurrent.HandleAsync(new GetCurrentListQuery(_bob));

        Assert.Null(ownList);
        Assert.Equal(listId.Value, (await GetCurrent.HandleAsync(new GetCurrentListQuery(_alice)))!.ListId);
    }
}
