using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shopping.Api.Tests;

/// <summary>
/// Swagger's Google login sends an access token, not a JWT. The API asks Google (here, a stub) whether the
/// token is valid and was issued to our client ID, then reads the verified email from the answer.
/// </summary>
[Collection(ApiCollection.Name)]
public class GoogleAccessTokenTests(ApiFixture api)
{
    [Fact]
    public async Task ValidAccessToken_IsAccepted_AndOpensAList()
    {
        var email = NewEmail();
        var client = api.Anonymous().WithBearer(FakeGoogleTokenInfo.TokenFor(GoogleScenario.Valid, email));

        var response = await client.PostAsync("/me/shopping-list", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ValidAccessToken_ResolvesToTheSameUserAsTheIdTokenForThatEmail()
    {
        var email = NewEmail();
        var accessClient = api.Anonymous().WithBearer(FakeGoogleTokenInfo.TokenFor(GoogleScenario.Valid, email));
        var idClient = api.ClientFor(email);

        var opened = await accessClient.PostAsync("/me/shopping-list", null);
        var current = await idClient.GetAsync("/me/shopping-list");

        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        var openedId = (await opened.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("listId").GetGuid();
        var currentId = (await current.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("listId").GetGuid();
        Assert.Equal(openedId, currentId);
    }

    [Theory]
    [InlineData(GoogleScenario.WrongClient)]
    [InlineData(GoogleScenario.Unverified)]
    [InlineData(GoogleScenario.NoEmail)]
    [InlineData(GoogleScenario.Rejected)]
    public async Task AccessTokenThatGoogleDoesNotVouchFor_Returns401(GoogleScenario scenario)
    {
        var client = api.Anonymous().WithBearer(FakeGoogleTokenInfo.TokenFor(scenario, NewEmail()));

        var response = await client.PostAsync("/me/shopping-list", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string NewEmail() => $"google-{Guid.NewGuid()}@example.com";
}
