# Shopping.Web

The MyHomeManager PWA: an Angular 22 front end for the Shopping API, built from the
[Figma designs](https://www.figma.com/design/lpNxT42VkScoF5R2NIFW86) ("Shopping – Mobile" and "Components").

## How it is built

- **Angular 22**, standalone components, **zoneless** change detection (no zone.js) and **signals** for all
  state: `signal`/`computed`/`effect`, `input()`/`model()`/`output()`, `httpResource` for reads and
  **signal forms** (`@angular/forms/signals`) for the add item, share and close list forms.
- New control flow (`@if`, `@for`, `@let`), lazy-loaded routes, `withComponentInputBinding()` for route params.
- **PWA**: Angular service worker (`ngsw-config.json`) caches the app shell; installable through
  `public/manifest.webmanifest`. It is only active in production builds.
- **Icons**: [Lucide](https://lucide.dev) through `@lucide/angular`, the signal-based package. **Font**: Inter,
  self-hosted from `@fontsource-variable/inter` so it works offline.
- **Tests**: Vitest through the Angular CLI (`@angular/build:unit-test`) with jsdom.

## Run it

From the repository root, `make web` (installs packages on first run, then starts on http://localhost:4200).
The dev server proxies `/api/*` to the API on http://localhost:5183 (`proxy.conf.json`), so start the API with
`make dev` in another terminal. Or, from this folder:

```bash
npm ci
npm start          # ng serve with the API proxy
npm test           # Vitest in watch mode
npm run test:ci    # one run with coverage
npm run build      # production build in dist/shopping-web/browser
```

## Configuration

Settings are read at startup from `public/config.json`, so one build can be deployed anywhere:

```json
{
  "apiBaseUrl": "/api",
  "google": { "clientId": "<Google web client id>" },
  "microsoft": { "clientId": "<Microsoft app (client) id>" }
}
```

For local development, put the client ids in `public/config.local.json` instead (git-ignored, merged on
top of `config.json` in dev builds only); see [docs/local-setup.md](../../../docs/local-setup.md).

The client ids must be the same ones the API validates (`Authentication:Google:ClientId`,
`Authentication:Microsoft:ClientId`). They are public values, not secrets. A sign-in button stays disabled
until its client id is set.

## Sign-in

The app asks Google or Microsoft for an **ID token** (`response_type=id_token`) and sends it to the API as a
bearer token, which is what the API validates today. The authorization code flow is not used because Google
requires the client secret to redeem a code for Web clients. The app checks `state` and `nonce`; the API
checks the signature, audience and verified email.

In each provider's console, add `http://localhost:4200/auth/callback` (and the production origin) as an
authorized redirect URI. In the Microsoft app registration, also enable **ID tokens** under
*Authentication → Implicit grant and hybrid flows*, and add the optional `email` claim to the ID token.

Tokens last about an hour. When the API answers 401, the app goes back to the sign-in screen and returns to
the same page afterwards.

## Names of other people

The API identifies people only by user id (a UUID v5 of their email). The app computes the same id for the
emails it knows, its own and the ones typed in the share sheet, and stores them on the device to show names.
Anyone else shows as "Member". See the pull request that added this app for the API change that would fix it.
