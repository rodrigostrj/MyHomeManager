using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Shopping.Domain.Common;

namespace Shopping.Api.Authentication;

/// <summary>
/// Sign-in with Google or Microsoft. The API accepts the providers' own ID tokens as bearer tokens and
/// never stores passwords. The user is identified by the verified email in the token.
/// </summary>
public static class ShoppingAuthentication
{
    public const string GoogleScheme = "Google";
    public const string MicrosoftScheme = "Microsoft";
    public const string Scheme = "Bearer";

    private const string GoogleIssuer = "https://accounts.google.com";
    private const string GoogleTokenInfoUrl = "https://oauth2.googleapis.com/tokeninfo";
    /// <summary>The named HttpClient used to ask Google about access tokens. Tests replace its handler.</summary>
    public const string GoogleTokenInfoClient = "GoogleTokenInfo";
    private const string MicrosoftIssuerPrefix = "https://login.microsoftonline.com/";

    public static IServiceCollection AddShoppingAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient(GoogleTokenInfoClient);

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = Scheme;
                options.DefaultChallengeScheme = Scheme;
            })
            .AddPolicyScheme(Scheme, "Google or Microsoft", options =>
                options.ForwardDefaultSelector = SelectProviderScheme)
            .AddJwtBearer(GoogleScheme, options =>
            {
                options.Authority = GoogleIssuer;
                options.Audience = configuration["Authentication:Google:ClientId"];
                options.MapInboundClaims = false;
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = AcceptGoogleAccessTokenAsync,
                    OnTokenValidated = context => RequireVerifiedEmail(context)
                };
            })
            .AddJwtBearer(MicrosoftScheme, options =>
            {
                options.Authority = "https://login.microsoftonline.com/common/v2.0";
                options.Audience = configuration["Authentication:Microsoft:ClientId"];
                options.MapInboundClaims = false;
                // Each tenant has its own issuer, so accept any tenant of the Microsoft login service.
                options.TokenValidationParameters.IssuerValidator = ValidateMicrosoftIssuer;
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(Scheme)
                .RequireAuthenticatedUser()
                .RequireClaim("email")
                .Build());

        return services;
    }

    /// <summary>The user id for the signed-in person, derived from the verified email.</summary>
    public static UserId GetUserId(this ClaimsPrincipal principal)
    {
        var email = principal.FindFirst("email")?.Value
            ?? throw new InvalidOperationException("The token has no email claim.");

        return UserId.FromEmail(email);
    }

    private static string SelectProviderScheme(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();

        if (!header.StartsWith("Bearer ", StringComparison.Ordinal))
            return GoogleScheme;

        try
        {
            var token = new JwtSecurityToken(header["Bearer ".Length..]);

            return token.Issuer.StartsWith(MicrosoftIssuerPrefix, StringComparison.Ordinal) ? MicrosoftScheme : GoogleScheme;
        }
        catch (ArgumentException)
        {
            // Malformed token: let the Google scheme reject it.
            return GoogleScheme;
        }
    }

    /// <summary>
    /// Swagger's Google login returns an access token, which is not a JWT, so JwtBearer cannot validate it.
    /// Google checks it instead, through tokeninfo. The token must have been issued to our client ID,
    /// otherwise any app could use its own Google login to call this API.
    /// </summary>
    private static async Task AcceptGoogleAccessTokenAsync(MessageReceivedContext context)
    {
        // JwtBearer reads the token from the header after this event, so context.Token is still null here.
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.Ordinal))
            return;

        var token = header["Bearer ".Length..].Trim();

        // Real ID tokens (JWTs) are validated by JwtBearer itself.
        if (token.Length == 0 || token.Split('.').Length == 3)
            return;

        var services = context.HttpContext.RequestServices;
        var clientId = services.GetRequiredService<IConfiguration>()["Authentication:Google:ClientId"];
        var cancellation = context.HttpContext.RequestAborted;

        if (string.IsNullOrEmpty(clientId))
        {
            context.Fail("Google sign-in is not configured.");
            return;
        }

        var http = services.GetRequiredService<IHttpClientFactory>().CreateClient(GoogleTokenInfoClient);
        using var response = await http.GetAsync($"{GoogleTokenInfoUrl}?access_token={Uri.EscapeDataString(token)}", cancellation);

        if (!response.IsSuccessStatusCode)
        {
            context.Fail("Google did not accept the access token.");
            return;
        }

        var info = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);

        var audience = info.TryGetProperty("aud", out var aud) ? aud.GetString() : null;
        var email = info.TryGetProperty("email", out var mail) ? mail.GetString() : null;
        var verified = info.TryGetProperty("email_verified", out var isVerified)
            && (isVerified.ValueKind == JsonValueKind.True || string.Equals(isVerified.ToString(), "true", StringComparison.OrdinalIgnoreCase));

        if (!string.Equals(audience, clientId, StringComparison.Ordinal))
        {
            context.Fail("The access token was issued to another application.");
            return;
        }

        if (string.IsNullOrEmpty(email) || !verified)
        {
            context.Fail("The Google account has no verified email address.");
            return;
        }

        var identity = new ClaimsIdentity(
            [new Claim("email", email), new Claim("email_verified", "true")],
            GoogleScheme);

        context.Principal = new ClaimsPrincipal(identity);
        context.Success();
    }

    private static Task RequireVerifiedEmail(TokenValidatedContext context)
    {
        // Google sends email_verified. Microsoft accounts do not, so only check it when it is present.
        var verified = context.Principal?.FindFirst("email_verified")?.Value;

        if (verified is not null && !string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase))
            context.Fail("The email address is not verified.");

        return Task.CompletedTask;
    }

    private static string ValidateMicrosoftIssuer(string issuer, SecurityToken token, TokenValidationParameters parameters)
    {
        if (issuer.StartsWith(MicrosoftIssuerPrefix, StringComparison.Ordinal) && issuer.EndsWith("/v2.0", StringComparison.Ordinal))
            return issuer;

        throw new SecurityTokenInvalidIssuerException($"Unexpected issuer '{issuer}'.");
    }
}
