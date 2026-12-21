import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideChevronRight, LucideShoppingCart } from '@lucide/angular';

/** Figma "List card": a list in the Lists screen, or a closed list in the history. */
@Component({
  selector: 'app-list-card',
  imports: [RouterLink, LucideShoppingCart, LucideChevronRight],
  template: `
    <a [routerLink]="history() ? ['/history', listId()] : ['/lists', listId()]">
      <span class="tile"><svg lucideShoppingCart [size]="22"></svg></span>
      <span class="text">
        <span class="title">{{ title() }}</span>
        <span class="subtitle">{{ subtitle() }}</span>
      </span>
      @if (history()) {
        <span class="badge">Closed</span>
      } @else {
        <span class="badge" [class.badge-accent]="owned()">{{ owned() ? 'Owner' : 'Shared' }}</span>
      }
      <svg lucideChevronRight [size]="20" class="chevron"></svg>
    </a>
  `,
  styles: `
    a {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: var(--space-lg);
      border-radius: var(--radius-lg);
      background: var(--color-surface);
      color: inherit;
      text-decoration: none;
    }
    .tile {
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      width: 44px;
      height: 44px;
      border-radius: var(--radius-md);
      background: var(--color-primary-soft);
      color: var(--color-primary);
    }
    .text {
      display: flex;
      flex: 1;
      flex-direction: column;
      gap: 2px;
      min-width: 0;
    }
    .title {
      font-size: 16px;
      font-weight: 600;
    }
    .subtitle {
      font-size: 13px;
      color: var(--color-text-muted);
    }
    .chevron {
      flex-shrink: 0;
      color: var(--color-text-muted);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListCard {
  readonly listId = input.required<string>();
  readonly title = input.required<string>();
  readonly subtitle = input.required<string>();
  readonly owned = input(false);
  /** A closed list: links to its read-only page and shows "Closed" instead of the role. */
  readonly history = input(false);
}
