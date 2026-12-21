import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LucideHistory } from '@lucide/angular';
import { injectListLabels } from '../../data/list-labels';
import { ShoppingApi } from '../../data/shopping-api';
import { ListCard } from '../../ui/list-card';

/** Every list the user closed, or was part of when it closed, newest first. Each opens read-only. */
@Component({
  selector: 'app-history-page',
  imports: [ListCard, LucideHistory],
  template: `
    <header class="app-bar"><h1>History</h1></header>
    <main class="content">
      @if (history.error()) {
        <div class="state">
          <p>We could not load your history.</p>
          <button type="button" class="btn btn-secondary" (click)="history.reload()">
            Try again
          </button>
        </div>
      } @else if (history.isLoading() && history.value().length === 0) {
        <div class="state" aria-busy="true">Loading…</div>
      } @else if (history.value().length === 0) {
        <div class="state">
          <svg lucideHistory [size]="44" class="illustration"></svg>
          <h2>No closed lists yet</h2>
          <p>When you close a list, it shows up here.</p>
        </div>
      } @else {
        @for (list of history.value(); track list.listId) {
          <app-list-card
            [listId]="list.listId"
            [title]="labels.title(list)"
            [subtitle]="labels.closedLine(list)"
            [history]="true"
          />
        }
      }
    </main>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100%;
    }
    .app-bar {
      padding: calc(8px + env(safe-area-inset-top)) var(--space-lg) 12px;
      h1 {
        margin: 0;
        font-size: 26px;
        font-weight: 700;
      }
    }
    .content {
      display: flex;
      flex: 1;
      flex-direction: column;
      gap: var(--space-sm);
      padding: 4px var(--space-lg) var(--space-lg);
    }
    .state {
      display: flex;
      flex: 1;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: var(--space-md);
      padding: var(--space-xl);
      color: var(--color-text-muted);
      text-align: center;
      h2 {
        margin: 0;
        font-size: 18px;
        color: var(--color-text);
      }
      p {
        margin: 0;
      }
    }
    .illustration {
      color: var(--color-primary);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HistoryPage {
  protected readonly labels = injectListLabels();
  protected readonly history = inject(ShoppingApi).historyResource();
}
