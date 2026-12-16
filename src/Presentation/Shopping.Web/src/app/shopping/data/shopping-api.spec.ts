import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fakeList } from '../../../testing/fakes';
import { provideTestConfig } from '../../core/config/app-config';
import { ShoppingApi } from './shopping-api';

describe('ShoppingApi', () => {
  let api: ShoppingApi;
  let backend: HttpTestingController;
  const id = 'list-1';

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideTestConfig({ apiBaseUrl: 'https://api.test' }),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    api = TestBed.inject(ShoppingApi);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('opens the user list with POST /me/shopping-list', async () => {
    const list = fakeList();
    const result = api.openMyList();

    const request = backend.expectOne('https://api.test/me/shopping-list');
    expect(request.request.method).toBe('POST');
    request.flush(list);

    expect(await result).toEqual(list);
  });

  it.each([
    [
      'addItem',
      () => api.addItem(id, 'Milk', 2),
      `/lists/${id}/items`,
      { name: 'Milk', quantity: 2 },
    ],
    ['removeItem', () => api.removeItem(id, 'i'), `/lists/${id}/items/i/remove`, null],
    ['markBought', () => api.markBought(id, 'i'), `/lists/${id}/items/i/bought`, null],
    ['undoBought', () => api.undoBought(id, 'i'), `/lists/${id}/items/i/undo-bought`, null],
    [
      'close',
      () => api.close(id, 'Corner Market'),
      `/lists/${id}/close`,
      { store: 'Corner Market' },
    ],
    [
      'share',
      () => api.share(id, 'marie@example.com'),
      `/lists/${id}/share`,
      { email: 'marie@example.com' },
    ],
    [
      'unshare',
      () => api.unshare(id, 'marie@example.com'),
      `/lists/${id}/unshare`,
      { email: 'marie@example.com' },
    ],
  ])('%s posts to the right endpoint', async (_name, call, path, body) => {
    const done = call();

    const request = backend.expectOne(`https://api.test${path}`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    request.flush(null, { status: 204, statusText: 'No Content' });

    await expect(done).resolves.toBeUndefined();
  });

  it('loads a list as a resource that follows the id', async () => {
    const loaded = TestBed.runInInjectionContext(() => {
      const idSignal = signal<string | undefined>(undefined);
      return { idSignal, resource: api.listResource(idSignal) };
    });

    TestBed.tick();
    backend.expectNone(() => true);

    loaded.idSignal.set('abc');
    TestBed.tick();
    backend.expectOne('https://api.test/lists/abc').flush(fakeList({ listId: 'abc' }));
    await TestBed.inject(ApplicationRef).whenStable();

    expect(loaded.resource.value()?.listId).toBe('abc');
  });
});
