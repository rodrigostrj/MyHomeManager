import { TestBed } from '@angular/core/testing';
import { RODRIGO, fakeIdToken, fakeSession, signInAs } from '../../../testing/fakes';
import { provideTestConfig } from '../config/app-config';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  const pending = { provider: 'google', state: 'state-1', nonce: 'nonce-1', returnUrl: '/lists' };

  function setup() {
    TestBed.configureTestingModule({
      providers: [provideTestConfig({ google: { clientId: 'google-client' } })],
    });
    return TestBed.inject(AuthService);
  }

  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
  });

  it('starts signed out', () => {
    const auth = setup();

    expect(auth.isSignedIn()).toBe(false);
    expect(auth.token()).toBeNull();
  });

  it('restores a stored session that has not expired', () => {
    signInAs();

    expect(setup().user()).toEqual({
      email: RODRIGO.email,
      name: 'Rodrigo Souto',
      userId: RODRIGO.userId,
    });
  });

  it('treats an expired session as signed out', () => {
    signInAs(fakeSession({ expiresAt: Date.now() - 1 }));

    expect(setup().isSignedIn()).toBe(false);
  });

  it('knows which providers have a client id', () => {
    const auth = setup();

    expect(auth.isConfigured('google')).toBe(true);
    expect(auth.isConfigured('microsoft')).toBe(false);
  });

  it('completes the sign-in from the callback fragment', async () => {
    sessionStorage.setItem('mhm.pending-sign-in', JSON.stringify(pending));
    const exp = Math.floor(Date.now() / 1000) + 3600;
    const token = fakeIdToken({
      email: 'Rodrigo@Example.com',
      name: 'Rodrigo Souto',
      nonce: 'nonce-1',
      exp,
    });
    const auth = setup();

    const returnUrl = await auth.completeSignIn(`#id_token=${token}&state=state-1`);

    expect(returnUrl).toBe('/lists');
    expect(auth.isSignedIn()).toBe(true);
    expect(auth.token()).toBe(token);
    expect(auth.session()).toMatchObject({
      provider: 'google',
      name: 'Rodrigo Souto',
      userId: RODRIGO.userId,
      expiresAt: exp * 1000,
    });
    TestBed.tick();
    expect(JSON.parse(localStorage.getItem('mhm.session')!)).toMatchObject({
      userId: RODRIGO.userId,
    });
  });

  it('rejects a callback whose state was not issued here', async () => {
    sessionStorage.setItem('mhm.pending-sign-in', JSON.stringify(pending));
    const token = fakeIdToken({ email: RODRIGO.email, nonce: 'nonce-1' });

    await expect(setup().completeSignIn(`#id_token=${token}&state=forged`)).rejects.toThrow(
      /did not match/,
    );
  });

  it('rejects a token issued for another request', async () => {
    sessionStorage.setItem('mhm.pending-sign-in', JSON.stringify(pending));
    const token = fakeIdToken({ email: RODRIGO.email, nonce: 'other' });

    await expect(setup().completeSignIn(`#id_token=${token}&state=state-1`)).rejects.toThrow(
      /not issued for this request/,
    );
  });

  it('passes on the error the provider sent back', async () => {
    sessionStorage.setItem('mhm.pending-sign-in', JSON.stringify(pending));

    await expect(
      setup().completeSignIn('#error=access_denied&error_description=Cancelled'),
    ).rejects.toThrow('Cancelled');
  });

  it('forgets the session on sign-out', () => {
    signInAs();
    const auth = setup();

    auth.signOut();
    TestBed.tick();

    expect(auth.isSignedIn()).toBe(false);
    expect(localStorage.getItem('mhm.session')).toBeNull();
  });
});
