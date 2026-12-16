import { fakeIdToken } from '../../../testing/fakes';
import { buildAuthorizeUrl, decodeJwt, parseCallbackFragment } from './oidc';

describe('oidc', () => {
  it.each([
    ['google', 'https://accounts.google.com/o/oauth2/v2/auth'],
    ['microsoft', 'https://login.microsoftonline.com/common/oauth2/v2.0/authorize'],
  ] as const)('asks %s for an ID token with the email scope', (provider, endpoint) => {
    const url = new URL(
      buildAuthorizeUrl({
        provider,
        clientId: 'client',
        redirectUri: 'https://app/auth/callback',
        state: 's',
        nonce: 'n',
      }),
    );

    expect(`${url.origin}${url.pathname}`).toBe(endpoint);
    expect(Object.fromEntries(url.searchParams)).toMatchObject({
      client_id: 'client',
      redirect_uri: 'https://app/auth/callback',
      response_type: 'id_token',
      scope: 'openid email profile',
      state: 's',
      nonce: 'n',
    });
  });

  it('reads the token, state and error from the fragment', () => {
    expect(parseCallbackFragment('#id_token=abc&state=xyz')).toEqual({
      idToken: 'abc',
      state: 'xyz',
      error: undefined,
    });
    expect(
      parseCallbackFragment('error=access_denied&error_description=User+cancelled').error,
    ).toBe('User cancelled');
  });

  it('decodes base64url claims, including non-ASCII names', () => {
    const token = fakeIdToken({ email: 'joao@example.com', name: 'João Ñandú', exp: 42 });

    expect(decodeJwt(token)).toEqual({ email: 'joao@example.com', name: 'João Ñandú', exp: 42 });
  });

  it('rejects something that is not a JWT', () => {
    expect(() => decodeJwt('opaque-access-token')).toThrow('Not a JWT.');
  });
});
