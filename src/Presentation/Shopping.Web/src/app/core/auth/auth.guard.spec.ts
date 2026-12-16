import { TestBed } from '@angular/core/testing';
import {
  Router,
  provideRouter,
  type ActivatedRouteSnapshot,
  type RouterStateSnapshot,
  type UrlTree,
} from '@angular/router';
import { signInAs } from '../../../testing/fakes';
import { provideTestConfig } from '../config/app-config';
import { signedInGuard, signedOutGuard } from './auth.guard';

describe('auth guards', () => {
  const route = {} as ActivatedRouteSnapshot;
  const state = { url: '/lists/42' } as RouterStateSnapshot;

  function setup() {
    TestBed.configureTestingModule({ providers: [provideTestConfig(), provideRouter([])] });
  }

  beforeEach(() => localStorage.clear());

  it('sends signed-out users to sign-in, remembering where they were going', () => {
    setup();

    const result = TestBed.runInInjectionContext(() => signedInGuard(route, state)) as UrlTree;

    expect(TestBed.inject(Router).serializeUrl(result)).toBe('/sign-in?returnUrl=%2Flists%2F42');
  });

  it('lets signed-in users through, and keeps them off the sign-in screen', () => {
    signInAs();
    setup();

    expect(TestBed.runInInjectionContext(() => signedInGuard(route, state))).toBe(true);
    const result = TestBed.runInInjectionContext(() => signedOutGuard(route, state)) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(result)).toBe('/');
  });
});
