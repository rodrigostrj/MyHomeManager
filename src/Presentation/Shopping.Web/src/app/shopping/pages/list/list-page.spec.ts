import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import {
  MARIE,
  RODRIGO,
  fakeItem,
  fakeList,
  fakeSession,
  signInAs,
} from '../../../../testing/fakes';
import { provideTestConfig } from '../../../core/config/app-config';
import type { ShoppingList } from '../../data/models';
import { ListPage } from './list-page';

describe('ListPage', () => {
  let fixture: ComponentFixture<ListPage>;
  let backend: HttpTestingController;
  const list = fakeList({
    sharedWith: [MARIE.userId],
    items: [
      fakeItem({ itemId: 'milk', name: 'Milk', quantity: 2, addedBy: MARIE.userId }),
      fakeItem({ itemId: 'bread', name: 'Bread' }),
      fakeItem({
        itemId: 'bananas',
        name: 'Bananas',
        quantity: 6,
        status: 'Bought',
        boughtBy: RODRIGO.userId,
      }),
    ],
  });
  const listUrl = `/api/lists/${list.listId}`;

  async function render(served: ShoppingList = list) {
    TestBed.configureTestingModule({
      providers: [
        provideTestConfig(),
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ListPage);
    fixture.componentRef.setInput('listId', served.listId);
    fixture.detectChanges();

    backend.expectOne(listUrl).flush(served);
    await fixture.whenStable();
  }

  /** Lets the awaited API call finish, then runs the effects it triggered (the reload). */
  async function settle() {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  /** Waits for a request that is sent after some async work (a promise chain, crypto). */
  const nextRequest = (url: string) =>
    vi.waitFor(() => {
      TestBed.tick();
      return backend.expectOne(url);
    });

  const text = () => (fixture.nativeElement as HTMLElement).textContent!.replace(/\s+/g, ' ');
  const query = <T extends Element>(selector: string) =>
    fixture.nativeElement.querySelector(selector) as T;

  beforeEach(() => {
    localStorage.clear();
    signInAs();
  });

  afterEach(() => backend.verify());

  it('shows the items to buy and the bought ones, with progress', async () => {
    await render();

    expect(query('h1').textContent).toBe('My list');
    expect(text()).toContain('To buy 2');
    expect(text()).toContain('Bought 1');
    expect(text()).toContain('Added by Member');
    expect(text()).toContain('Bought by Rodrigo');
    expect(text()).toContain('1 of 3 bought');
    expect(query('[role=progressbar]').getAttribute('aria-valuenow')).toBe('1');
  });

  it('ticks an item at once and tells the API', async () => {
    await render();

    query<HTMLButtonElement>('[aria-label="Mark as bought: Milk"]').click();
    await fixture.whenStable();
    expect(text()).toContain('2 of 3 bought');

    backend
      .expectOne(`${listUrl}/items/milk/bought`)
      .flush(null, { status: 204, statusText: 'No Content' });
    await settle();
    backend.expectOne(listUrl).flush(list);
  });

  it('adds what was typed when Enter is pressed', async () => {
    await render();
    const input = query<HTMLInputElement>('#quick-add');

    input.value = 'Coffee beans';
    input.dispatchEvent(new Event('input'));
    query<HTMLFormElement>('form.add-bar').dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();

    const request = backend.expectOne(`${listUrl}/items`);
    expect(request.request.body).toEqual({ name: 'Coffee beans', quantity: null });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle();
    backend.expectOne(listUrl).flush(list);
    await fixture.whenStable();

    expect(input.value).toBe('');
  });

  it('lets only the owner share', async () => {
    await render();
    expect(query('[aria-label="Share list"]')).not.toBeNull();

    TestBed.resetTestingModule();
    localStorage.clear();
    signInAs(fakeSession({ email: MARIE.email, userId: MARIE.userId, name: 'Marie' }));
    await render();

    expect(query('h1').textContent).toBe('Shared list');
    expect(query('[aria-label="Share list"]')).toBeNull();
  });

  it('closes the list with the store and goes to the next one', async () => {
    await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    query<HTMLButtonElement>('.footer .btn-primary').click();
    await fixture.whenStable();
    expect(text()).toContain('Close list #12?');
    expect(text()).toContain('2 items still to buy carry over to list #13');

    const store = query<HTMLInputElement>('#close-store');
    store.value = 'Corner Market';
    store.dispatchEvent(new Event('input'));
    query<HTMLFormElement>('app-close-list-sheet form').dispatchEvent(
      new Event('submit', { cancelable: true }),
    );
    await fixture.whenStable();

    const close = backend.expectOne(`${listUrl}/close`);
    expect(close.request.body).toEqual({ store: 'Corner Market' });
    close.flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    backend.expectOne('/api/me/lists').flush([fakeList({ listId: 'next', number: 13 })]);
    await settle();
    expect(navigate).toHaveBeenCalledWith(['/lists', 'next'], { replaceUrl: true });
  });

  it('shares the list and remembers the email to show the name', async () => {
    await render(fakeList());

    query<HTMLButtonElement>('[aria-label="Share list"]').click();
    await fixture.whenStable();
    const email = query<HTMLInputElement>('#share-email');
    email.value = 'marie@example.com';
    email.dispatchEvent(new Event('input'));
    query<HTMLFormElement>('app-share-sheet form').dispatchEvent(
      new Event('submit', { cancelable: true }),
    );
    await fixture.whenStable();

    backend
      .expectOne(`/api/lists/${list.listId}/share`)
      .flush(null, { status: 204, statusText: 'No Content' });
    (await nextRequest(listUrl)).flush(fakeList({ sharedWith: [MARIE.userId] }));
    await fixture.whenStable();

    expect(query('app-share-sheet').textContent).toContain('marie@example.com');
    expect(query('app-share-sheet').textContent).toContain('Remove');
  });

  it('cannot be closed before anything is bought', async () => {
    await render(fakeList({ items: [fakeItem()] }));

    expect(query<HTMLButtonElement>('.footer .btn-primary').disabled).toBe(true);
  });

  it('shows the empty state for a list with no items', async () => {
    await render(fakeList());

    expect(text()).toContain('Nothing to buy yet');
    expect(query('.footer')).toBeNull();
  });
});
