import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MARIE, fakeItem, fakeList, signInAs } from '../../../../testing/fakes';
import { provideTestConfig } from '../../../core/config/app-config';
import { PeopleDirectory } from '../../../core/people/people-directory';
import { HistoryListPage } from './history-list-page';

describe('HistoryListPage', () => {
  let fixture: ComponentFixture<HistoryListPage>;
  let backend: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    signInAs();
    TestBed.configureTestingModule({
      providers: [
        provideTestConfig(),
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    fixture = TestBed.createComponent(HistoryListPage);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('shows what was bought, and how many items were carried over', async () => {
    await TestBed.inject(PeopleDirectory).remember(MARIE.email);
    fixture.componentRef.setInput('listId', 'closed');
    fixture.detectChanges();

    backend.expectOne('/api/lists/closed').flush(
      fakeList({
        listId: 'closed',
        name: 'Last week',
        number: 11,
        status: 'Closed',
        closedAt: '2026-12-03T10:00:00Z',
        store: 'Corner Market',
        sharedWith: [MARIE.userId],
        items: [
          fakeItem({ name: 'Milk', quantity: 2, status: 'Bought', boughtBy: MARIE.userId }),
          fakeItem({ name: 'Bread' }),
        ],
      }),
    );
    await fixture.whenStable();

    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelector('h1')!.textContent).toBe('Last week');
    expect(element.querySelector('.row .name')!.textContent).toBe('Milk');
    expect(element.querySelector('.row .meta')!.textContent).toBe('Bought by Marie');
    expect(element.querySelector('.quantity')!.textContent).toBe('×2');
    expect(element.textContent).toContain('1 item was carried over to the next list.');
    // Read-only: nothing to tick, edit or remove.
    expect(element.querySelector('[role=checkbox]')).toBeNull();
    expect(element.querySelector('button')).toBeNull();
  });
});
