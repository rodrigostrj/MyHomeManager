import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { LucideCheck, LucideX } from '@lucide/angular';
import type { ListItem } from '../data/models';

/** Figma "Item row" (Pending / Bought). The circle toggles the item; the cross removes a pending item. */
@Component({
  selector: 'app-item-row',
  imports: [LucideCheck, LucideX],
  template: `
    <button
      type="button"
      class="checkbox"
      role="checkbox"
      [attr.aria-checked]="bought()"
      [attr.aria-label]="(bought() ? 'Mark as not bought: ' : 'Mark as bought: ') + item().name"
      [disabled]="busy()"
      (click)="toggle.emit()"
    >
      @if (bought()) {
        <svg lucideCheck [size]="16" [strokeWidth]="3"></svg>
      }
    </button>
    <div class="text">
      <span class="name">{{ item().name }}</span>
      <span class="meta">{{ meta() }}</span>
    </div>
    <span class="quantity" [attr.aria-label]="'Quantity ' + item().quantity"
      >×{{ item().quantity }}</span
    >
    @if (!bought()) {
      <button
        type="button"
        class="remove"
        [attr.aria-label]="'Remove ' + item().name"
        [disabled]="busy()"
        (click)="remove.emit()"
      >
        <svg lucideX [size]="18"></svg>
      </button>
    }
  `,
  styleUrl: './item-row.scss',
  host: { '[class.bought]': 'bought()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ItemRow {
  readonly item = input.required<ListItem>();
  /** "Added by Marie" or "Bought by Rodrigo". */
  readonly meta = input('');
  readonly busy = input(false);

  readonly toggle = output<void>();
  readonly remove = output<void>();

  protected readonly bought = computed(() => this.item().status === 'Bought');
}
