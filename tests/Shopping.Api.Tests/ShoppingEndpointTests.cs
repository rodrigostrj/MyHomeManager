using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shopping.Domain.Common;

namespace Shopping.Api.Tests;

/// <summary>Full HTTP flows through the real pipeline (sign-in, routing, handlers) and a real PostgreSQL database.</summary>
[Collection(ApiCollection.Name)]
public class ShoppingEndpointTests(ApiFixture api)
{
    private const string AliceEmail = "alice@example.com";
    private const string BobEmail = "bob@example.com";
    private const string CarolEmail = "carol@example.com";

    private static readonly Guid Alice = UserId.FromEmail(AliceEmail).Value;
    private static readonly Guid Bob = UserId.FromEmail(BobEmail).Value;

    [Fact]
    public async Task GetMyList_BeforeOpening_Returns404()
    {
        var client = api.ClientFor($"new-{Guid.NewGuid()}@example.com");

        var response = await client.GetAsync("/me/shopping-list");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OpenMyList_ReturnsListNumberOne_AndIsIdempotent()
    {
        var client = api.ClientFor($"open-{Guid.NewGuid()}@example.com");

        var first = await OpenAsync(client);
        var second = await OpenAsync(client);

        Assert.Equal(1, first.GetProperty("number").GetInt32());
        Assert.Equal(first.GetProperty("listId").GetGuid(), second.GetProperty("listId").GetGuid());
    }

    [Fact]
    public async Task AddItem_ThenGetList_ReturnsItemInCamelCaseShape()
    {
        var email = $"shape-{Guid.NewGuid()}@example.com";
        var client = api.ClientFor(email);
        var listId = await ListIdAsync(client);

        var add = await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        Assert.Equal(HttpStatusCode.NoContent, add.StatusCode);

        var list = await GetListAsync(client, listId);
        Assert.Equal(listId, list.GetProperty("listId").GetGuid());
        Assert.Equal(1, list.GetProperty("number").GetInt32());
        Assert.Equal(UserId.FromEmail(email).Value, list.GetProperty("ownerId").GetGuid());
        Assert.Empty(list.GetProperty("sharedWith").EnumerateArray());

        var item = Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal("Milk", item.GetProperty("name").GetString());
        Assert.Equal(1, item.GetProperty("quantity").GetInt32());
        Assert.Equal("Pending", item.GetProperty("status").GetString());
        Assert.Equal(UserId.FromEmail(email).Value, item.GetProperty("addedBy").GetGuid());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("boughtBy").ValueKind);
        Assert.True(item.TryGetProperty("itemId", out _));
    }

    [Fact]
    public async Task AddSameItemTwice_IncreasesQuantityOfThePendingItem()
    {
        var client = api.ClientFor($"merge-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);

        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = 1 });
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "milk", quantity = 2 });

        var item = Assert.Single((await GetListAsync(client, listId)).GetProperty("items").EnumerateArray());
        Assert.Equal(3, item.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task MarkAsBoughtThenUndo_RoundTripsStatusAndBuyer()
    {
        var client = api.ClientFor($"bought-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        var milk = await ItemIdAsync(client, listId, "Milk");

        var bought = await client.PostAsync($"/lists/{listId}/items/{milk}/bought", null);
        Assert.Equal(HttpStatusCode.NoContent, bought.StatusCode);
        var boughtItem = Assert.Single((await GetListAsync(client, listId)).GetProperty("items").EnumerateArray());
        Assert.Equal("Bought", boughtItem.GetProperty("status").GetString());
        Assert.True(boughtItem.GetProperty("boughtBy").ValueKind != JsonValueKind.Null);

        var undo = await client.PostAsync($"/lists/{listId}/items/{milk}/undo-bought", null);
        Assert.Equal(HttpStatusCode.NoContent, undo.StatusCode);
        var pendingItem = Assert.Single((await GetListAsync(client, listId)).GetProperty("items").EnumerateArray());
        Assert.Equal("Pending", pendingItem.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, pendingItem.GetProperty("boughtBy").ValueKind);
    }

    [Fact]
    public async Task RemovePendingItem_RemovesItFromList()
    {
        var client = api.ClientFor($"remove-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        var milk = await ItemIdAsync(client, listId, "Milk");

        var response = await client.PostAsync($"/lists/{listId}/items/{milk}/remove", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await GetListAsync(client, listId)).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task RemoveBoughtItem_Returns409()
    {
        var client = api.ClientFor($"removebought-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        var milk = await ItemIdAsync(client, listId, "Milk");
        await client.PostAsync($"/lists/{listId}/items/{milk}/bought", null);

        var response = await client.PostAsync($"/lists/{listId}/items/{milk}/remove", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UndoBoughtOnPendingItem_Returns409()
    {
        var client = api.ClientFor($"undo-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        var milk = await ItemIdAsync(client, listId, "Milk");

        var response = await client.PostAsync($"/lists/{listId}/items/{milk}/undo-bought", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ActionOnUnknownItem_Returns404()
    {
        var client = api.ClientFor($"unknown-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });

        var response = await client.PostAsync($"/lists/{listId}/items/{Guid.NewGuid()}/bought", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CloseList_WithBoughtItems_OpensNextListWithPendingItemsCarriedOver()
    {
        var client = api.ClientFor($"close-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Detergent", quantity = 2 });
        var milk = await ItemIdAsync(client, listId, "Milk");
        await client.PostAsync($"/lists/{listId}/items/{milk}/bought", null);

        var close = await client.PostAsJsonAsync($"/lists/{listId}/close", new { store = "Corner Market" });

        Assert.Equal(HttpStatusCode.NoContent, close.StatusCode);
        var next = await client.GetFromJsonAsync<JsonElement>("/me/shopping-list");
        Assert.Equal(2, next.GetProperty("number").GetInt32());
        var carried = Assert.Single(next.GetProperty("items").EnumerateArray());
        Assert.Equal("Detergent", carried.GetProperty("name").GetString());
        Assert.Equal(2, carried.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task CloseList_WithNothingBought_Returns422WithRuleTitle()
    {
        var client = api.ClientFor($"nothing-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });

        var response = await client.PostAsJsonAsync($"/lists/{listId}/close", new { store = (string?)null });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rule violated", problem.GetProperty("title").GetString());
        Assert.Equal("Nothing has been bought yet. A list cannot be closed empty.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Sharing_LetsTheOtherUserUseTheList_AndOnlyTheOwnerCanShare()
    {
        var owner = api.ClientFor(AliceEmail);
        var friend = api.ClientFor(BobEmail);
        var listId = await ListIdAsync(owner);

        var share = await owner.PostAsJsonAsync($"/lists/{listId}/share", new { email = BobEmail });
        Assert.Equal(HttpStatusCode.NoContent, share.StatusCode);

        var friendLists = await friend.GetFromJsonAsync<JsonElement>("/me/lists");
        Assert.Contains(friendLists.EnumerateArray(), list => list.GetProperty("listId").GetGuid() == listId);

        var add = await friend.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Bread", quantity = (int?)null });
        Assert.Equal(HttpStatusCode.NoContent, add.StatusCode);
        var list = await GetListAsync(owner, listId);
        Assert.Contains(list.GetProperty("sharedWith").EnumerateArray(), user => user.GetGuid() == Bob);
        Assert.Equal(Bob, Assert.Single(list.GetProperty("items").EnumerateArray()).GetProperty("addedBy").GetGuid());

        var reshare = await friend.PostAsJsonAsync($"/lists/{listId}/share", new { email = CarolEmail });
        Assert.Equal(HttpStatusCode.Forbidden, reshare.StatusCode);
    }

    [Fact]
    public async Task Unsharing_RemovesTheOtherUsersAccess()
    {
        var owner = api.ClientFor($"unshare-owner-{Guid.NewGuid()}@example.com");
        var friendEmail = $"unshare-friend-{Guid.NewGuid()}@example.com";
        var friend = api.ClientFor(friendEmail);
        var listId = await ListIdAsync(owner);
        await owner.PostAsJsonAsync($"/lists/{listId}/share", new { email = friendEmail });

        var unshare = await owner.PostAsJsonAsync($"/lists/{listId}/unshare", new { email = friendEmail });

        Assert.Equal(HttpStatusCode.NoContent, unshare.StatusCode);
        var response = await friend.GetAsync($"/lists/{listId}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetList_BySomeoneWithoutAccess_Returns403_AndUnknownListReturns404()
    {
        var owner = api.ClientFor($"private-{Guid.NewGuid()}@example.com");
        var stranger = api.ClientFor(CarolEmail);
        var listId = await ListIdAsync(owner);

        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/lists/{listId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/lists/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Rename_ChangesTheNameSeenByTheOwnerAndSharedUsers()
    {
        var owner = api.ClientFor($"rename-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(owner);
        await owner.PostAsJsonAsync($"/lists/{listId}/share", new { email = BobEmail });

        var rename = await owner.PatchAsJsonAsync($"/lists/{listId}", new { name = "Weekly shop" });

        Assert.Equal(HttpStatusCode.NoContent, rename.StatusCode);
        Assert.Equal("Weekly shop", (await GetListAsync(owner, listId)).GetProperty("name").GetString());
        var bob = api.ClientFor(BobEmail);
        Assert.Equal("Weekly shop", (await GetListAsync(bob, listId)).GetProperty("name").GetString());
    }

    [Fact]
    public async Task NewList_IsNamedMyList_InTheResponse()
    {
        var client = api.ClientFor($"default-name-{Guid.NewGuid()}@example.com");

        var opened = await OpenAsync(client);

        Assert.Equal("My List", opened.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Rename_WithEmptyName_Returns400()
    {
        var client = api.ClientFor($"empty-name-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);

        var response = await client.PatchAsJsonAsync($"/lists/{listId}", new { name = "   " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rename_ByStranger_Returns403()
    {
        var owner = api.ClientFor($"owner-rename-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(owner);
        var stranger = api.ClientFor($"stranger-rename-{Guid.NewGuid()}@example.com");

        var response = await stranger.PatchAsJsonAsync($"/lists/{listId}", new { name = "Mine" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task EditItem_ChangesNameAndQuantity()
    {
        var client = api.ClientFor($"edit-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = 1 });
        var milk = await ItemIdAsync(client, listId, "Milk");

        var response = await client.PatchAsJsonAsync(
            $"/lists/{listId}/items/{milk}", new { name = "Oat milk", quantity = 3 });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var item = (await GetListAsync(client, listId)).GetProperty("items").EnumerateArray().Single();
        Assert.Equal("Oat milk", item.GetProperty("name").GetString());
        Assert.Equal(3, item.GetProperty("quantity").GetInt32());
        Assert.Equal(milk, item.GetProperty("itemId").GetGuid());
    }

    [Fact]
    public async Task EditItem_QuantityOnly_LeavesTheNameAlone()
    {
        var client = api.ClientFor($"qty-only-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Eggs", quantity = 6 });
        var eggs = await ItemIdAsync(client, listId, "Eggs");

        var response = await client.PatchAsJsonAsync($"/lists/{listId}/items/{eggs}", new { quantity = 12 });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var item = (await GetListAsync(client, listId)).GetProperty("items").EnumerateArray().Single();
        Assert.Equal("Eggs", item.GetProperty("name").GetString());
        Assert.Equal(12, item.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task EditItem_WithNoFields_Returns400()
    {
        var client = api.ClientFor($"no-fields-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Eggs", quantity = (int?)null });
        var eggs = await ItemIdAsync(client, listId, "Eggs");

        var response = await client.PatchAsJsonAsync($"/lists/{listId}/items/{eggs}", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EditItem_ToANameAnotherPendingItemHas_Returns409()
    {
        var client = api.ClientFor($"dup-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Bread", quantity = (int?)null });
        var bread = await ItemIdAsync(client, listId, "Bread");

        var response = await client.PatchAsJsonAsync($"/lists/{listId}/items/{bread}", new { name = "MILK" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task EditItem_OfBoughtItem_Returns409()
    {
        var client = api.ClientFor($"bought-edit-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        var milk = await ItemIdAsync(client, listId, "Milk");
        await client.PostAsync($"/lists/{listId}/items/{milk}/bought", null);

        var response = await client.PatchAsJsonAsync($"/lists/{listId}/items/{milk}", new { quantity = 2 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task History_ListsClosedListsWithTheirStoreAndName_NewestFirst()
    {
        var client = api.ClientFor($"history-{Guid.NewGuid()}@example.com");
        var listId = await ListIdAsync(client);
        await client.PatchAsJsonAsync($"/lists/{listId}", new { name = "Weekly shop" });
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = (int?)null });
        await client.PostAsync($"/lists/{listId}/items/{await ItemIdAsync(client, listId, "Milk")}/bought", null);
        await client.PostAsJsonAsync($"/lists/{listId}/close", new { store = "Corner Market" });

        var response = await client.GetAsync("/me/history");

        response.EnsureSuccessStatusCode();
        var history = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        var entry = Assert.Single(history);
        Assert.Equal(listId, entry.GetProperty("listId").GetGuid());
        Assert.Equal("Weekly shop", entry.GetProperty("name").GetString());
        Assert.Equal("Closed", entry.GetProperty("status").GetString());
        Assert.Equal("Corner Market", entry.GetProperty("store").GetString());
        Assert.Equal(JsonValueKind.String, entry.GetProperty("closedAt").ValueKind);
    }

    [Fact]
    public async Task History_OfNewUser_IsEmptyArray()
    {
        var client = api.ClientFor($"no-history-{Guid.NewGuid()}@example.com");

        var response = await client.GetAsync("/me/history");

        response.EnsureSuccessStatusCode();
        Assert.Empty((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
    }

    [Fact]
    public async Task History_RequiresSignIn()
    {
        var response = await api.Anonymous().GetAsync("/me/history");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<JsonElement> OpenAsync(HttpClient client)
    {
        var response = await client.PostAsync("/me/shopping-list", null);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<Guid> ListIdAsync(HttpClient client) =>
        (await OpenAsync(client)).GetProperty("listId").GetGuid();

    private static async Task<JsonElement> GetListAsync(HttpClient client, Guid listId)
    {
        var response = await client.GetAsync($"/lists/{listId}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<Guid> ItemIdAsync(HttpClient client, Guid listId, string name)
    {
        var list = await GetListAsync(client, listId);
        var item = list.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("name").GetString() == name);
        return item.GetProperty("itemId").GetGuid();
    }
}
