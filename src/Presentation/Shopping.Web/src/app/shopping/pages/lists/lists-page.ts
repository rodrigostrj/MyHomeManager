import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { PeopleDirectory } from '../../../core/people/people-directory';
import { injectListLabels } from '../../data/list-labels';
import type { ShoppingList } from '../../data/models';
import { ShoppingApi } from '../../data/shopping-api';
import { ListCard } from '../../ui/list-card';

/** Figma "05 · My lists": the user's own list and the lists shared with them. */
@Component({
  selector: 'app-lists-page',
  imports: [ListCard],
  template: `
    <header class="app-bar"><h1>Lists</h1></header>
    <main class="content">
      @if (lists.error()) {
        <div class="state">
          <p>We could not load your lists.</p>
          <button type="button" class="btn btn-secondary" (click)="lists.reload()">
            Try again
          </button>
        </div>
      } @else if (lists.isLoading() && lists.value().length === 0) {
        <div class="state" aria-busy="true">Loading…</div>
      } @else {
        <h2 class="section-header">Yours</h2>
        @for (list of yours(); track list.listId) {
          <app-list-card
            [listId]="list.listId"
            [title]="labels.title(list)"
            [subtitle]="labels.summary(list)"
            [owned]="true"
          />
        } @empty {
          <p class="hint">Your list opens when you go to the home screen.</p>
        }

        @if (shared().length > 0) {
          <h2 class="section-header">Shared with you</h2>
          @for (list of shared(); track list.listId) {
            <app-list-card
              [listId]="list.listId"
              [title]="labels.title(list)"
              [subtitle]="subtitle(list)"
            />
          }
        }
      }
    </main>
  `,
  styles: `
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
      flex-direction: column;
      gap: var(--space-sm);
      padding: 4px var(--space-lg) var(--space-lg);
    }
    .section-header {
      margin: 0;
    }
    .hint {
      margin: 0;
      padding: 0 4px;
      font-size: 14px;
      color: var(--color-text-muted);
    }
    .state {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-lg);
      padding: var(--space-xl);
      color: var(--color-text-muted);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListsPage {
  private readonly people = inject(PeopleDirectory);
  protected readonly labels = injectListLabels();
  protected readonly lists = inject(ShoppingApi).myListsResource();

  protected readonly yours = computed(() =>
    this.lists.value().filter((list) => this.people.isMe(list.ownerId)),
  );
  protected readonly shared = computed(() =>
    this.lists.value().filter((list) => !this.people.isMe(list.ownerId)),
  );

  /** "Marie’s list · #7 · 1 to buy": the owner comes first, because the name is the title. */
  protected subtitle(list: ShoppingList): string {
    return [this.labels.ownerLine(list), this.labels.summary(list)].filter(Boolean).join(' · ');
  }
}
