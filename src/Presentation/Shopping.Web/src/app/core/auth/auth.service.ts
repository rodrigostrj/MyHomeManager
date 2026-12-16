import { DOCUMENT } from '@angular/common';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { injectConfig } from '../config/app-config';
import { userIdFromEmail } from '../people/user-id';
import {
  buildAuthorizeUrl,
  decodeJwt,
  parseCallbackFragment,
  randomToken,
  type Provider,
} from './oidc';
import { isExpired, type Session } from './session';

const SESSION_KEY = 'mhm.session';
const PENDING_KEY = 'mhm.pending-sign-in';

interface PendingSignIn {
  provider: Provider;
  state: string;
  nonce: string;
  returnUrl: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly document = inject(DOCUMENT);
  private readonly config = injectConfig();
  private readonly storage = this.document.defaultView?.localStorage;
  private readonly sessionStorage = this.document.defaultView?.sessionStorage;

  private readonly _session = signal<Session | null>(this.readSession());

  readonly session = this._session.asReadonly();
  readonly user = computed(() => {
    const session = this._session();
    return session ? { email: session.email, name: session.name, userId: session.userId } : null;
  });

  constructor() {
    effect(() => {
      const session = this._session();
      if (session) this.storage?.setItem(SESSION_KEY, JSON.stringify(session));
      else this.storage?.removeItem(SESSION_KEY);
    });
  }

  /** True when there is a token that has not expired yet. Not a signal: expiry is about time. */
  isSignedIn(): boolean {
    const session = this._session();
    return session !== null && !isExpired(session);
  }

  token(): string | null {
    return this.isSignedIn() ? this._session()!.idToken : null;
  }

  isConfigured(provider: Provider): boolean {
    return this.config()[provider].clientId.length > 0;
  }

  /** Sends the browser to the provider. It comes back on `/auth/callback`. */
  signIn(provider: Provider, returnUrl = '/'): void {
    const pending: PendingSignIn = {
      provider,
      state: randomToken(),
      nonce: randomToken(),
      returnUrl,
    };
    this.sessionStorage?.setItem(PENDING_KEY, JSON.stringify(pending));

    this.document.location.assign(
      buildAuthorizeUrl({
        provider,
        clientId: this.config()[provider].clientId,
        redirectUri: this.redirectUri(),
        state: pending.state,
        nonce: pending.nonce,
      }),
    );
  }

  /**
   * Finishes the sign-in from the fragment the provider sent back.
   * Returns the URL to go to next, or throws with a message the user can read.
   */
  async completeSignIn(fragment: string): Promise<string> {
    const pending = this.takePending();
    const result = parseCallbackFragment(fragment);

    if (result.error) throw new Error(result.error);
    if (!pending || !result.idToken || result.state !== pending.state)
      throw new Error(
        'The sign-in response did not match a sign-in started here. Please try again.',
      );

    const claims = decodeJwt(result.idToken);
    if (claims.nonce !== pending.nonce)
      throw new Error('The sign-in response was not issued for this request.');

    const email = claims.email ?? claims.preferred_username;
    if (!email?.includes('@')) throw new Error('Your account did not share an email address.');

    this._session.set({
      provider: pending.provider,
      idToken: result.idToken,
      email,
      name: claims.name ?? claims.given_name ?? '',
      userId: await userIdFromEmail(email),
      expiresAt: (claims.exp ?? 0) * 1000,
    });

    return pending.returnUrl;
  }

  signOut(): void {
    this._session.set(null);
  }

  private redirectUri(): string {
    return new URL('auth/callback', this.document.baseURI).toString();
  }

  private takePending(): PendingSignIn | null {
    const raw = this.sessionStorage?.getItem(PENDING_KEY);
    this.sessionStorage?.removeItem(PENDING_KEY);
    return raw ? (JSON.parse(raw) as PendingSignIn) : null;
  }

  private readSession(): Session | null {
    try {
      const raw = this.storage?.getItem(SESSION_KEY);
      return raw ? (JSON.parse(raw) as Session) : null;
    } catch {
      return null;
    }
  }
}
