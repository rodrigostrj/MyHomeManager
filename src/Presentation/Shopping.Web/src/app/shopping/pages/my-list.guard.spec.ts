import { TestBed } from '@angular/core/testing';
import {
  Router,
  provideRouter,
  type ActivatedRouteSnapshot,
  type RouterStateSnapshot,
  type UrlTree,
} from '@angular/router';
import { fakeList } from '../../../testing/fakes';
import { ShoppingApi } from '../data/shopping-api';
import { Toasts } from '../../ui/toaster';
import { myListGuard } from './my-list.guard';

describe('myListGuard', () => {
  const run = () =>
    TestBed.runInInjectionContext(() =>
      myListGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    ) as Promise<UrlTree>;

  function setup(openMyList: () => Promise<unknown>) {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: ShoppingApi, useValue: { openMyList } }],
    });
  }

  it('opens the user list and goes to it', async () => {
    setup(() => Promise.resolve(fakeList({ listId: 'abc' })));

    expect(TestBed.inject(Router).serializeUrl(await run())).toBe('/lists/abc');
  });

  it('falls back to all lists, with a message, when the API fails', async () => {
    setup(() => Promise.reject(new Error('Down')));

    expect(TestBed.inject(Router).serializeUrl(await run())).toBe('/lists');
    expect(TestBed.inject(Toasts).message()).toBe('Down');
  });
});
