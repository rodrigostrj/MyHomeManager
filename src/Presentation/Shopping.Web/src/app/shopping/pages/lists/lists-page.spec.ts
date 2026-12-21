import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MARIE, fakeItem, fakeList, signInAs } from '../../../../testing/fakes';
import { provideTestConfig } from '../../../core/config/app-config';
import { PeopleDirectory } from '../../../core/people/people-directory';
import { ListsPage } from './lists-page';

describe('ListsPage', () => {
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
  });

  it('separates the user list from the lists shared with them', async () => {
    await TestBed.inject(PeopleDirectory).remember(MARIE.email);
    const fixture = TestBed.createComponent(ListsPage);
    fixture.detectChanges();

    TestBed.inject(HttpTestingController)
      .expectOne('/api/me/lists')
      .flush([
        fakeList({
          listId: 'mine',
          name: 'Weekly shop',
          items: [fakeItem(), fakeItem({ status: 'Bought' })],
        }),
        fakeList({
          listId: 'maries',
          name: 'Party',
          number: 7,
          ownerId: MARIE.userId,
          items: [fakeItem()],
        }),
      ]);
    await fixture.whenStable();

    const cards = Array.from(
      fixture.nativeElement.querySelectorAll('app-list-card'),
    ) as HTMLElement[];
    const read = (card: HTMLElement) =>
      ['.title', '.subtitle', '.badge'].map((selector) =>
        card.querySelector(selector)!.textContent!.trim(),
      );
    expect(cards.map(read)).toEqual([
      ['Weekly shop', '#12 · 1 to buy · 1 bought', 'Owner'],
      ['Party', 'Marie’s list · #7 · 1 to buy', 'Shared'],
    ]);
    expect(cards[1].querySelector('a')!.getAttribute('href')).toBe('/lists/maries');
  });
});
