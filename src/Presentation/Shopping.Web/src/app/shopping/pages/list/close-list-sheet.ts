import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { FormField, FormRoot, form, maxLength } from '@angular/forms/signals';
import { LucideCheck, LucideRepeat } from '@lucide/angular';
import { BottomSheet } from '../../../ui/bottom-sheet';
import { Toasts } from '../../../ui/toaster';
import { STORE_MAX_LENGTH, boughtItems, pendingItems, type ShoppingList } from '../../data/models';
import { describeError } from '../../data/problem';
import { ShoppingApi } from '../../data/shopping-api';

/** Figma "04 · Close list": ends the trip, optionally naming the store. */
@Component({
  selector: 'app-close-list-sheet',
  imports: [BottomSheet, FormField, FormRoot, LucideCheck, LucideRepeat],
  template: `
    <app-bottom-sheet
      [heading]="'Close list #' + list().number + '?'"
      [description]="
        'This ends the trip. List #' +
        (list().number + 1) +
        ' opens with the items still to buy, shared with the same people.'
      "
      [(open)]="open"
    >
      <div class="summary">
        <p>
          <svg lucideCheck [size]="20" class="check"></svg>
          {{ bought() }} bought {{ bought() === 1 ? 'item goes' : 'items go' }} to history
        </p>
        <p>
          <svg lucideRepeat [size]="20" class="repeat"></svg>
          {{ pending() }} {{ pending() === 1 ? 'item' : 'items' }} still to buy carry over to list
          #{{ list().number + 1 }}
        </p>
      </div>

      <form [formRoot]="form" novalidate>
        <div class="field">
          <label for="close-store">Store (optional)</label>
          <input
            id="close-store"
            autocomplete="off"
            placeholder="Where did you shop?"
            [formField]="form.store"
          />
          @if (form.store().invalid()) {
            <span class="error">{{ form.store().errors()[0].message }}</span>
          }
        </div>
        <div class="actions">
          <button type="submit" class="btn btn-primary btn-block" [disabled]="form().submitting()">
            Close list
          </button>
          <button type="button" class="btn btn-ghost btn-block" (click)="open.set(false)">
            Cancel
          </button>
        </div>
      </form>
    </app-bottom-sheet>
  `,
  styles: `
    .summary {
      display: flex;
      flex-direction: column;
      gap: 12px;
      padding: var(--space-lg);
      border-radius: var(--radius-md);
      background: var(--color-bg);
      p {
        display: flex;
        align-items: center;
        gap: 12px;
        margin: 0;
        font-size: 15px;
        font-weight: 500;
      }
      svg {
        flex-shrink: 0;
      }
      .check {
        color: var(--color-primary);
      }
      .repeat {
        color: var(--color-accent);
      }
    }
    form {
      display: flex;
      flex-direction: column;
      gap: var(--space-lg);
    }
    .actions {
      display: flex;
      flex-direction: column;
      gap: var(--space-sm);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CloseListSheet {
  private readonly api = inject(ShoppingApi);
  private readonly toasts = inject(Toasts);

  readonly open = model(false);
  readonly list = input.required<ShoppingList>();
  readonly closed = output<ShoppingList>();

  protected readonly bought = computed(() => boughtItems(this.list()).length);
  protected readonly pending = computed(() => pendingItems(this.list()).length);

  protected readonly model = signal({ store: '' });
  protected readonly form = form(
    this.model,
    (close) =>
      maxLength(close.store, STORE_MAX_LENGTH, {
        message: `At most ${STORE_MAX_LENGTH} characters.`,
      }),
    {
      submission: {
        action: async (close) => {
          const list = this.list();
          try {
            await this.api.close(list.listId, close.store().value().trim() || null);
            this.open.set(false);
            this.closed.emit(list);
          } catch (error) {
            this.toasts.show(describeError(error));
          }
          return undefined;
        },
      },
    },
  );

  constructor() {
    effect(() => {
      if (this.open()) untracked(() => this.model.set({ store: '' }));
    });
  }
}
