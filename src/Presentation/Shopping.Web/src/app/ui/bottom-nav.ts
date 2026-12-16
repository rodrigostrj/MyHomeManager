import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { LucideHistory, LucideShoppingCart, LucideUser } from '@lucide/angular';

/** Figma "Bottom nav": Lists, History (not built yet), Account. */
@Component({
  selector: 'app-bottom-nav',
  imports: [RouterLink, RouterLinkActive, LucideShoppingCart, LucideHistory, LucideUser],
  template: `
    <nav aria-label="Main">
      <a routerLink="/lists" routerLinkActive="active" ariaCurrentWhenActive="page">
        <svg lucideShoppingCart></svg>
        <span>Lists</span>
      </a>
      <span class="tab" aria-disabled="true">
        <svg lucideHistory></svg>
        <span>History · soon</span>
      </span>
      <a routerLink="/account" routerLinkActive="active" ariaCurrentWhenActive="page">
        <svg lucideUser></svg>
        <span>Account</span>
      </a>
    </nav>
  `,
  styles: `
    nav {
      display: flex;
      height: calc(80px + env(safe-area-inset-bottom) - 24px);
      min-height: 80px;
      padding: var(--space-sm) var(--space-sm) max(24px, env(safe-area-inset-bottom));
      border-top: 1px solid var(--color-border);
      background: var(--color-surface);
    }
    a,
    .tab {
      flex: 1;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: var(--space-xs);
      font-size: 12px;
      font-weight: 500;
      color: var(--color-text-muted);
      text-decoration: none;
    }
    .tab {
      cursor: default;
    }
    a.active {
      color: var(--color-primary);
      font-weight: 600;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BottomNav {}
