using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace Shopping.Api.Tests;

/// <summary>
/// Stands in for Google's tokeninfo endpoint. The scenario and the email are encoded in the access token,
/// so each test controls what "Google" answers without any network call.
/// Token format: ya29.&lt;scenario&gt;_&lt;hex-encoded email&gt;
/// </summary>
internal sealed class FakeGoogleTokenInfo : HttpMessageHandler
{
    private const string Prefix = "ya29.";

    public static string TokenFor(GoogleScenario scenario, string email) =>
        $"{Prefix}{scenario}_{Convert.ToHexString(Encoding.UTF8.GetBytes(email))}";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = Uri.UnescapeDataString(request.RequestUri!.Query.Split('=', 2)[1]);
        var (scenario, email) = Parse(token);

        return scenario switch
        {
            GoogleScenario.Rejected => new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = JsonContent.Create(new { error = "invalid_token" })
            },
            _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(Info(scenario, email))
            }
        };
    }

    private static object Info(GoogleScenario scenario, string email) => scenario switch
    {
        GoogleScenario.WrongClient => new { aud = "someone-elses-client", email, email_verified = "true", scope = "openid email" },
        GoogleScenario.Unverified => new { aud = ApiFixture.TestClientId, email, email_verified = "false", scope = "openid email" },
        GoogleScenario.NoEmail => new { aud = ApiFixture.TestClientId, email_verified = "true", scope = "openid" },
        _ => new { aud = ApiFixture.TestClientId, email, email_verified = "true", scope = "openid email" }
    };

    private static (GoogleScenario Scenario, string Email) Parse(string token)
    {
        var body = token[Prefix.Length..];
        var separator = body.IndexOf('_');
        var scenario = Enum.Parse<GoogleScenario>(body[..separator]);
        var email = Encoding.UTF8.GetString(Convert.FromHexString(body[(separator + 1)..]));

        return (scenario, email);
    }
}

public enum GoogleScenario
{
    Valid,
    WrongClient,
    Unverified,
    NoEmail,
    Rejected
}
