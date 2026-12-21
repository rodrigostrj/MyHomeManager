import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideArrowLeft, LucideShoppingCart } from '@lucide/angular';
import { PeopleDirectory } from '../../../core/people/people-directory';
import { injectListLabels } from '../../data/list-labels';
import { boughtItems, pendingItems } from '../../data/models';
import { ShoppingApi } from '../../data/shopping-api';

/** A closed list, read-only: what was bought, and what was carried over to the next list. */
@Component({
  selector: 'app-history-list-page',
  imports: [RouterLink, LucideArrowLeft, LucideShoppingCart],
  template: `
    @if (list.hasValue()) {
      @let current = list.value();
      <header class="app-bar">
        <a routerLink="/history" class="back" aria-label="Back to history">
          <svg lucideArrowLeft [size]="22"></svg>
        </a>
        <div class="title">
          <h1>{{ labels.title(current) }}</h1>
          <p>{{ labels.closedLine(current) }}</p>
        </div>
      </header>

      <main class="content">
        <h2 class="section-header">
          Bought <span class="count">{{ bought().length }}</span>
        </h2>
        @if (bought().length > 0) {
          <ul>
            @for (item of bought(); track item.itemId) {
              <li class="row">
                <svg lucideShoppingCart [size]="18" class="icon"></svg>
                <div class="text">
                  <span class="name">{{ item.name }}</span>
                  <span class="meta">{{ labels.itemMeta(item) }}</span>
                </div>
                <span class="quantity">×{{ item.quantity }}</span>
              </li>
            }
          </ul>
        } @else {
          <p class="hint">Nothing was bought on this list.</p>
        }

        @if (carried().length > 0) {
          <p class="hint">
            {{ carried().length }} {{ carried().length === 1 ? 'item was' : 'items were' }} carried
            over to the next list.
          </p>
        }
      </main>
    } @else if (list.error()) {
      <div class="state">
        <p>We could not load this list.</p>
        <a routerLink="/history" class="btn btn-secondary">Back to history</a>
      </div>
    } @else {
      <div class="state" aria-busy="true">Loading…</div>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100%;
    }
    .app-bar {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: calc(8px + env(safe-area-inset-top)) var(--space-lg) 12px;
      h1 {
        margin: 0;
        font-size: 26px;
        font-weight: 700;
      }
      p {
        margin: 0;
        font-size: 13px;
        color: var(--color-text-muted);
      }
    }
    .back {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 40px;
      height: 40px;
      border-radius: var(--radius-full);
      background: var(--color-surface);
      color: var(--color-text);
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
    ul {
      display: flex;
      flex-direction: column;
      gap: var(--space-sm);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .row {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: var(--space-md) var(--space-lg);
      border-radius: var(--radius-md);
      background: var(--color-surface);
    }
    .icon {
      flex-shrink: 0;
      color: var(--color-primary);
    }
    .text {
      display: flex;
      flex: 1;
      flex-direction: column;
      gap: 2px;
      min-width: 0;
    }
    .name {
      font-size: 16px;
      font-weight: 500;
      overflow-wrap: anywhere;
    }
    .meta,
    .hint {
      margin: 0;
      font-size: 13px;
      color: var(--color-text-muted);
    }
    .quantity {
      flex-shrink: 0;
      padding: 4px 10px;
      border-radius: var(--radius-full);
      background: var(--color-primary-soft);
      color: var(--color-primary);
      font-size: 13px;
      font-weight: 600;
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
export class HistoryListPage {
  /** From the route (`/history/:listId`). */
  readonly listId = input.required<string>();

  protected readonly people = inject(PeopleDirectory);
  protected readonly labels = injectListLabels();
  protected readonly list = inject(ShoppingApi).listResource(this.listId);

  protected readonly bought = computed(() =>
    this.list.hasValue() ? boughtItems(this.list.value()) : [],
  );
  protected readonly carried = computed(() =>
    this.list.hasValue() ? pendingItems(this.list.value()) : [],
  );
}
