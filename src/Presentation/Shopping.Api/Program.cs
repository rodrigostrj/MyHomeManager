using Shopping.Api;
using Shopping.Api.Authentication;
using Shopping.Api.Telemetry;
using Shopping.Application.Commands;
using Shopping.Application.Queries;
using Shopping.Repository;

var builder = WebApplication.CreateBuilder(args);

builder.AddShoppingTelemetry();

builder.Services.AddShoppingPersistence(builder.Configuration.GetConnectionString("Shopping")
    ?? throw new InvalidOperationException("Connection string 'Shopping' is not configured."));

builder.Services.AddShoppingAuthentication(builder.Configuration);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<OpenMyListHandler>();
builder.Services.AddScoped<AddItemHandler>();
builder.Services.AddScoped<RemoveItemHandler>();
builder.Services.AddScoped<MarkItemAsBoughtHandler>();
builder.Services.AddScoped<UndoItemBoughtHandler>();
builder.Services.AddScoped<CloseShoppingListHandler>();
builder.Services.AddScoped<ShareListHandler>();
builder.Services.AddScoped<UnshareListHandler>();
builder.Services.AddScoped<GetCurrentListHandler>();
builder.Services.AddScoped<GetListHandler>();
builder.Services.AddScoped<GetAccessibleListsHandler>();
builder.Services.AddScoped<GetHistoryHandler>();
builder.Services.AddScoped<RenameListHandler>();
builder.Services.AddScoped<EditItemHandler>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ShoppingExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
const string GoogleOAuthScheme = "GoogleOAuth";

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(ShoppingAuthentication.Scheme, new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste a Google or Microsoft token (ID token or access token)."
    });
    options.AddSecurityDefinition(GoogleOAuthScheme, new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.OAuth2,
        Description = "Sign in with Google. Development only.",
        Flows = new Microsoft.OpenApi.OpenApiOAuthFlows
        {
            AuthorizationCode = new Microsoft.OpenApi.OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri("https://accounts.google.com/o/oauth2/v2/auth"),
                TokenUrl = new Uri("https://oauth2.googleapis.com/token"),
                Scopes = new Dictionary<string, string>
                {
                    ["openid"] = "Identify the signed-in user",
                    ["email"] = "Read the verified email address"
                }
            }
        }
    });
    options.AddSecurityRequirement(document => new Microsoft.OpenApi.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.OpenApiSecuritySchemeReference(ShoppingAuthentication.Scheme, document)] = []
    });
    options.AddSecurityRequirement(document => new Microsoft.OpenApi.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.OpenApiSecuritySchemeReference(GoogleOAuthScheme, document)] = ["openid", "email"]
    });
});

var app = builder.Build();

app.UseExceptionHandler();

// Before UseAuthentication/UseAuthorization: the fallback policy requires sign-in for every
// request that is not an endpoint, and Swagger is middleware, not an endpoint.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        // Authorization code flow with PKCE. Google's Web clients still require the client secret,
        // so Swagger UI gets it from configuration. Use this only in development.
        options.OAuthClientId(app.Configuration["Authentication:Google:ClientId"]);
        options.OAuthClientSecret(app.Configuration["Authentication:Google:ClientSecret"]);
        options.OAuthUsePkce();
        options.OAuthScopeSeparator(" ");
        options.OAuthAppName("MyHomeManager (dev)");
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapShoppingEndpoints();

app.Run();

public partial class Program { }
