# Local setup: run the API and the PWA with Google sign-in

This gets the whole Shopping app running on your machine: PostgreSQL in Docker, the API on
http://localhost:5183 and the PWA on http://localhost:4200, with sign-in through your Google account.

Nothing secret goes into git. The Google **client ID** is a public value (it is visible in every
browser that signs in), but it still lives in git-ignored files locally so the committed config stays
generic. The **client secret** is only needed by Swagger UI, and stays in .NET user secrets.

## 1. Create the Google OAuth client (once)

In the [Google Cloud console](https://console.cloud.google.com/):

1. Create a project, for example `myhomemanager-dev`, or pick an existing one.
2. Open **Google Auth Platform** (called **APIs & Services → OAuth consent screen** in older menus)
   and click **Get started**:
   - App name `MyHomeManager (dev)`, your email as support and developer contact.
   - Audience: **External**. Leave the publishing status on **Testing**.
   - Under **Audience → Test users**, add every Google account that should be able to sign in
     (yours, and the people you will share lists with). In Testing, nobody else can sign in.
   - Scopes: none to add. The app asks only for `openid`, `email` and `profile`, which need no review.
3. Go to **Clients → Create client** (or **Credentials → Create credentials → OAuth client ID**):
   - Application type: **Web application**. Name: `MyHomeManager local`.
   - **Authorized JavaScript origins**:
     - `http://localhost:4200` (the PWA)
     - `http://localhost:5183` (Swagger UI)
   - **Authorized redirect URIs**:
     - `http://localhost:4200/auth/callback` (the PWA)
     - `http://localhost:5183/swagger/oauth2-redirect.html` (Swagger UI)
   - Create. Copy the **Client ID** (`….apps.googleusercontent.com`) and the **Client secret**.

Changes to origins and redirect URIs can take a few minutes to apply.

### Why the PWA needs no secret

The PWA uses the OpenID Connect ID token flow (`response_type=id_token`): Google sends an ID token
straight back to `/auth/callback`, and the PWA sends it to the API as the bearer token. No code is
exchanged, so no secret is involved. The code flow with PKCE would not work from the browser,
because Google still requires the client secret to redeem a code for Web application clients.

Swagger UI is different: it uses the code flow with PKCE, so it needs the secret. That is fine in
development only, which is the only place Swagger is enabled.

## 2. Configure the API

The API checks that every Google token was issued for your client ID (`Authentication:Google:ClientId`
is the expected audience; the issuer `https://accounts.google.com` is fixed in code). From the
repository root:

```bash
cp .env.example .env          # then set POSTGRES_PASSWORD in .env

API=src/Presentation/Shopping.Api
dotnet user-secrets set "ConnectionStrings:Shopping" "Host=localhost;Port=5432;Database=myhomemanager;Username=postgres;Password=<POSTGRES_PASSWORD>" --project $API
dotnet user-secrets set "Authentication:Google:ClientId" "<client id>.apps.googleusercontent.com" --project $API
dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>" --project $API   # Swagger UI only
```

User secrets are stored in your user profile, outside the repository.

## 3. Configure the PWA

Create `src/Presentation/Shopping.Web/public/config.local.json` (git-ignored; there is an example in
`config.local.example.json`) with the **same** client ID:

```json
{
  "google": { "clientId": "<client id>.apps.googleusercontent.com" }
}
```

In development the PWA loads `config.json` and then merges `config.local.json` on top. Production
builds read only `config.json`. Restart `make web` after creating the file: the dev server picks up
new files in `public/` only when it starts.

## 4. Run it

Needs Docker, the .NET 10 SDK and Node.js 22.22+ (or 24.15+). In two terminals at the repository root:

```bash
make dev    # PostgreSQL + API on http://localhost:5183 (Swagger at /swagger)
make web    # PWA on http://localhost:4200, /api is proxied to the API
```

Open http://localhost:4200 and choose **Continue with Google**. Use `localhost`, not `127.0.0.1`:
Google treats them as different origins.

## Troubleshooting

| What you see | Cause and fix |
|---|---|
| Google: `Error 400: redirect_uri_mismatch` | The redirect URI is not exactly `http://localhost:4200/auth/callback` in the client, or you opened the app on another host or port. |
| Google: `Access blocked … has not completed the Google verification process` | The account is not a test user. Add it under **Audience → Test users**. |
| The **Continue with Google** button is disabled | The PWA has no client ID: check `public/config.local.json` and restart `make web`. |
| Signed in, then sent straight back to sign-in | The API answered 401: its `Authentication:Google:ClientId` differs from the PWA's, or the API is not running. The API log shows the reason (`make dev` logs authentication at Debug level). |
| Lists fail to load with a 500 | The database is not up or the connection string is wrong: `make up`, then check the user secret. |

## Microsoft sign-in (optional)

Register an app in [Microsoft Entra](https://entra.microsoft.com/) → **App registrations → New registration**:
supported account types *any organizational directory and personal Microsoft accounts*, platform
**Web** with redirect URI `http://localhost:4200/auth/callback`. Under
**Authentication**, tick **ID tokens**; under **Token configuration**, add the optional claim `email`
to the ID token. Then set the application (client) ID in both places:

```bash
dotnet user-secrets set "Authentication:Microsoft:ClientId" "<application id>" --project src/Presentation/Shopping.Api
```

```json
{
  "google": { "clientId": "…" },
  "microsoft": { "clientId": "<application id>" }
}
```
