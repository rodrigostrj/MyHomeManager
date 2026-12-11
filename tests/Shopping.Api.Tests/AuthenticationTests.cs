using System.Net;
using System.Net.Http.Headers;

namespace Shopping.Api.Tests;

/// <summary>Only verified sign-ins from the configured providers get in.</summary>
[Collection(ApiCollection.Name)]
public class AuthenticationTests(ApiFixture api)
{
    [Fact]
    public async Task NoToken_Returns401()
    {
        var response = await api.Anonymous().GetAsync("/me/shopping-list");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MalformedToken_Returns401()
    {
        var client = api.Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.jwt");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/me/shopping-list")).StatusCode);
    }

    [Fact]
    public async Task TokenForAnotherClientId_Returns401()
    {
        var client = api.Anonymous().WithBearer(TestTokens.For("alice@example.com", audience: "someone-else"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/me/shopping-list")).StatusCode);
    }

    [Fact]
    public async Task ExpiredToken_Returns401()
    {
        var client = api.Anonymous().WithBearer(TestTokens.For("alice@example.com", expires: DateTime.UtcNow.AddHours(-2)));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/me/shopping-list")).StatusCode);
    }

    [Fact]
    public async Task GoogleTokenWithUnverifiedEmail_Returns401()
    {
        var client = api.Anonymous().WithBearer(TestTokens.For("alice@example.com", emailVerified: false));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/me/shopping-list")).StatusCode);
    }

    [Fact]
    public async Task ValidToken_IsAccepted()
    {
        var client = api.ClientFor($"valid-{Guid.NewGuid()}@example.com");

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/me/shopping-list")).StatusCode);
    }
}
