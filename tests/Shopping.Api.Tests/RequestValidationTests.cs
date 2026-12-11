using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace Shopping.Api.Tests;

/// <summary>Bad input must produce a clean 4xx, never a 500.</summary>
[Collection(ApiCollection.Name)]
public class RequestValidationTests(ApiFixture api)
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddItem_BlankName_Returns400(string name)
    {
        var (client, listId) = await OpenListAsync();

        var response = await client.PostAsJsonAsync($"/lists/{listId}/items", new { name, quantity = (int?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddItem_NameTooLong_Returns400()
    {
        var (client, listId) = await OpenListAsync();

        var response = await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = new string('a', 101), quantity = (int?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(101)]
    [InlineData(1000)]
    public async Task AddItem_QuantityOutOfRange_Returns400(int quantity)
    {
        var (client, listId) = await OpenListAsync();

        var response = await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddItem_QuantityAtMaximum_IsAccepted()
    {
        var (client, listId) = await OpenListAsync();

        var response = await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = 100 });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task AddItem_SameItemPushingQuantityOverMaximum_Returns400()
    {
        var (client, listId) = await OpenListAsync();
        await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = 60 });

        var response = await client.PostAsJsonAsync($"/lists/{listId}/items", new { name = "Milk", quantity = 41 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddItem_MalformedJson_Returns400()
    {
        var (client, listId) = await OpenListAsync();
        var content = new StringContent("{ \"name\": ", Encoding.UTF8, "application/json");

        var response = await client.PostAsync($"/lists/{listId}/items", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public async Task Share_InvalidEmail_Returns400(string email)
    {
        var (client, listId) = await OpenListAsync();

        var response = await client.PostAsJsonAsync($"/lists/{listId}/share", new { email });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Share_WithOwnEmail_Returns400()
    {
        var email = $"self-{Guid.NewGuid()}@example.com";
        var client = api.ClientFor(email);
        var listId = (await (await client.PostAsync("/me/shopping-list", null)).Content.ReadFromJsonAsync<System.Text.Json.JsonElement>())
            .GetProperty("listId").GetGuid();

        var response = await client.PostAsJsonAsync($"/lists/{listId}/share", new { email });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetList_MalformedListId_Returns404()
    {
        var response = await api.ClientFor("someone@example.com").GetAsync("/lists/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ItemAction_MalformedItemId_Returns404()
    {
        var (client, listId) = await OpenListAsync();

        var response = await client.PostAsync($"/lists/{listId}/items/not-a-guid/bought", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<(HttpClient Client, Guid ListId)> OpenListAsync()
    {
        var client = api.ClientFor($"validate-{Guid.NewGuid()}@example.com");
        var open = await client.PostAsync("/me/shopping-list", null);
        open.EnsureSuccessStatusCode();
        var listId = (await open.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("listId").GetGuid();
        return (client, listId);
    }
}
