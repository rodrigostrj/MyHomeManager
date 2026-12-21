import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { fakeList, signInAs } from '../../../../testing/fakes';
import { provideTestConfig } from '../../../core/config/app-config';
import { HistoryPage } from './history-page';

describe('HistoryPage', () => {
  const closedDate = new Intl.DateTimeFormat(undefined, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  }).format(new Date('2026-12-03T10:00:00Z'));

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

  it('lists the closed lists, each linking to its read-only page', async () => {
    const fixture = TestBed.createComponent(HistoryPage);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/me/history')
      .flush([
        fakeList({
          listId: 'closed',
          name: 'Last week',
          number: 11,
          status: 'Closed',
          closedAt: '2026-12-03T10:00:00Z',
          store: 'Corner Market',
        }),
      ]);
    await fixture.whenStable();

    const card = fixture.nativeElement.querySelector('app-list-card') as HTMLElement;
    expect(card.querySelector('.title')!.textContent).toBe('Last week');
    expect(card.querySelector('.subtitle')!.textContent).toBe(
      `Closed ${closedDate} · Corner Market`,
    );
    expect(card.querySelector('.badge')!.textContent).toBe('Closed');
    expect(card.querySelector('a')!.getAttribute('href')).toBe('/history/closed');
  });

  it('explains itself when nothing was closed yet', async () => {
    const fixture = TestBed.createComponent(HistoryPage);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne('/api/me/history').flush([]);
    await fixture.whenStable();

    expect(fixture.nativeElement.textContent).toContain('No closed lists yet');
    expect(fixture.nativeElement.querySelector('app-list-card')).toBeNull();
  });
});
