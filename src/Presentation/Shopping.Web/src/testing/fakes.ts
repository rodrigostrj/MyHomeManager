import type { IdTokenClaims } from '../app/core/auth/oidc';
import type { Session } from '../app/core/auth/session';
import type { ListItem, ShoppingList } from '../app/shopping/data/models';

/** An unsigned JWT with the given claims. The app never verifies signatures; the API does. */
export function fakeIdToken(claims: IdTokenClaims): string {
  const encode = (value: object) =>
    btoa(String.fromCharCode(...new TextEncoder().encode(JSON.stringify(value))))
      .replaceAll('+', '-')
      .replaceAll('/', '_')
      .replaceAll('=', '');

  return `${encode({ alg: 'RS256', typ: 'JWT' })}.${encode(claims)}.signature`;
}

// UUID v5 of these emails, as Shopping.Domain computes them (checked in user-id.spec.ts).
export const RODRIGO = {
  email: 'rodrigo@example.com',
  userId: '0a9b3ae0-f918-53cb-8305-d6750d6aca5d',
};
export const MARIE = { email: 'marie@example.com', userId: '0a137ed6-cbd9-5500-8bfb-87252ab9a2bb' };

export function fakeSession(overrides: Partial<Session> = {}): Session {
  return {
    provider: 'google',
    idToken: fakeIdToken({ email: RODRIGO.email }),
    email: RODRIGO.email,
    name: 'Rodrigo Souto',
    userId: RODRIGO.userId,
    expiresAt: Date.now() + 3_600_000,
    ...overrides,
  };
}

export function signInAs(session: Session = fakeSession()): void {
  localStorage.setItem('mhm.session', JSON.stringify(session));
}

let itemCounter = 0;

export function fakeItem(overrides: Partial<ListItem> = {}): ListItem {
  itemCounter++;
  return {
    itemId: `00000000-0000-4000-8000-${String(itemCounter).padStart(12, '0')}`,
    name: `Item ${itemCounter}`,
    quantity: 1,
    status: 'Pending',
    addedBy: RODRIGO.userId,
    boughtBy: null,
    ...overrides,
  };
}

export function fakeList(overrides: Partial<ShoppingList> = {}): ShoppingList {
  return {
    listId: '11111111-1111-4111-8111-111111111111',
    name: 'Weekly shop',
    number: 12,
    ownerId: RODRIGO.userId,
    status: 'Open',
    openedAt: '2026-12-01T09:00:00Z',
    closedAt: null,
    store: null,
    sharedWith: [],
    items: [],
    ...overrides,
  };
}
