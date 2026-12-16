/**
 * The smallest OpenID Connect flow the API accepts: the browser is sent to Google or Microsoft and
 * comes back with an ID token in the URL fragment (`response_type=id_token`). The API validates the
 * token's signature and audience; the app only checks `state` and `nonce` to reject replayed or
 * forged redirects, and reads the email and name to show them.
 *
 * Why not the authorization code flow with PKCE: Google requires the client secret to redeem a code
 * from a Web client, and a browser app cannot keep a secret. The ID token flow needs no secret.
 */
export type Provider = 'google' | 'microsoft';

export const AUTHORIZE_ENDPOINTS: Record<Provider, string> = {
  google: 'https://accounts.google.com/o/oauth2/v2/auth',
  microsoft: 'https://login.microsoftonline.com/common/oauth2/v2.0/authorize',
};

export interface AuthorizeRequest {
  provider: Provider;
  clientId: string;
  redirectUri: string;
  state: string;
  nonce: string;
}

export function buildAuthorizeUrl(request: AuthorizeRequest): string {
  const url = new URL(AUTHORIZE_ENDPOINTS[request.provider]);
  url.search = new URLSearchParams({
    client_id: request.clientId,
    redirect_uri: request.redirectUri,
    response_type: 'id_token',
    response_mode: 'fragment',
    scope: 'openid email profile',
    state: request.state,
    nonce: request.nonce,
    prompt: 'select_account',
  }).toString();

  return url.toString();
}

export interface IdTokenClaims {
  email?: string;
  email_verified?: boolean | string;
  /** Microsoft puts the email here when the optional `email` claim is not configured. */
  preferred_username?: string;
  name?: string;
  given_name?: string;
  nonce?: string;
  exp?: number;
}

/** Reads the claims of a JWT without verifying it. The API verifies every token it receives. */
export function decodeJwt(token: string): IdTokenClaims {
  const [, payload] = token.split('.');
  if (!payload) throw new Error('Not a JWT.');

  const base64 = payload.replaceAll('-', '+').replaceAll('_', '/');
  const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
  const json = new TextDecoder().decode(Uint8Array.from(atob(padded), (c) => c.charCodeAt(0)));

  return JSON.parse(json) as IdTokenClaims;
}

export interface CallbackResult {
  idToken?: string;
  state?: string;
  error?: string;
}

export function parseCallbackFragment(fragment: string): CallbackResult {
  const params = new URLSearchParams(fragment.startsWith('#') ? fragment.slice(1) : fragment);

  return {
    idToken: params.get('id_token') ?? undefined,
    state: params.get('state') ?? undefined,
    error: params.get('error_description') ?? params.get('error') ?? undefined,
  };
}

export function randomToken(): string {
  return crypto.randomUUID().replaceAll('-', '');
}
