import type { Provider } from './oidc';

/** Who is signed in, and the token sent to the API. Kept in localStorage between visits. */
export interface Session {
  provider: Provider;
  idToken: string;
  email: string;
  /** Full name from the token, when the provider shares it (can be empty). */
  name: string;
  /** The user id the API derives from the email (UUID v5). */
  userId: string;
  /** Milliseconds since the epoch. */
  expiresAt: number;
}

export function isExpired(session: Session, now = Date.now()): boolean {
  // A minute early, so a request does not leave with a token that expires on the way.
  return session.expiresAt - 60_000 <= now;
}
