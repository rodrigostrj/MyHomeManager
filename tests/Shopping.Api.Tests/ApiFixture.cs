using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Shopping.Api.Authentication;
using Testcontainers.PostgreSql;

namespace Shopping.Api.Tests;

/// <summary>Starts one PostgreSQL container and an in-memory API host pointing at it.</summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string TestClientId = "test-client";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    private WebApplicationFactory<Program>? _factory;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        _factory = new ConnectionOverrideFactory(_container.GetConnectionString());
    }

    /// <summary>An HTTP client that signs in as the given email (through a real token, validated by the API).</summary>
    public HttpClient ClientFor(string email) =>
        Factory.CreateClient().WithBearer(TestTokens.For(email));

    /// <summary>An HTTP client with no credentials.</summary>
    public HttpClient Anonymous() => Factory.CreateClient();

    public WebApplicationFactory<Program> Factory =>
        _factory ?? throw new InvalidOperationException("Fixture not initialized.");

    public async Task DisposeAsync()
    {
        _factory?.Dispose();
        await _container.DisposeAsync();
    }
}

internal static class HttpClientExtensions
{
    public static HttpClient WithBearer(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

/// <summary>Test-only ID tokens, signed with a key that only the test host trusts.</summary>
public static class TestTokens
{
    private static readonly SymmetricSecurityKey Key =
        new(Encoding.UTF8.GetBytes("test-signing-key-for-api-tests-only-0123456789"));

    public static string For(
        string email,
        string issuer = "https://accounts.google.com",
        string audience = ApiFixture.TestClientId,
        bool emailVerified = true,
        DateTime? expires = null)
    {
        var claims = new[]
        {
            new Claim("email", email),
            new Claim("email_verified", emailVerified ? "true" : "false")
        };

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expires ?? DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Makes the Google scheme accept the test tokens instead of fetching Google's keys.</summary>
    public static void TrustTestTokens(JwtBearerOptions options)
    {
        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(new OpenIdConnectConfiguration());
        options.TokenValidationParameters.IssuerSigningKey = Key;
        options.TokenValidationParameters.ValidIssuer = "https://accounts.google.com";
        options.TokenValidationParameters.ValidAudience = ApiFixture.TestClientId;
    }
}

internal sealed class ConnectionOverrideFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Shopping", connectionString);
        builder.UseSetting("Authentication:Google:ClientId", ApiFixture.TestClientId);
        // Keep test output readable: no OpenTelemetry console dump.
        builder.UseSetting("Telemetry:ConsoleExporter", "false");

        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<JwtBearerOptions>(ShoppingAuthentication.GoogleScheme, TestTokens.TrustTestTokens);

            // Google's tokeninfo endpoint is replaced by an in-process stub: no network, no real accounts.
            services.AddHttpClient(ShoppingAuthentication.GoogleTokenInfoClient)
                .ConfigurePrimaryHttpMessageHandler(() => new FakeGoogleTokenInfo());
        });
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
