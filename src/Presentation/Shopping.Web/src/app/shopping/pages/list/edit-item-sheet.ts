import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { FormField, FormRoot, form, max, maxLength, min, required } from '@angular/forms/signals';
import { BottomSheet } from '../../../ui/bottom-sheet';
import { QuantityStepper } from '../../../ui/quantity-stepper';
import { Toasts } from '../../../ui/toaster';
import { ITEM_NAME_MAX_LENGTH, QUANTITY_MAX, QUANTITY_MIN, type ListItem } from '../../data/models';
import { describeError } from '../../data/problem';
import { ShoppingApi } from '../../data/shopping-api';

/**
 * Changes a pending item's name or quantity. Only the fields that changed are sent, and the API
 * rejects a name that another pending item already has.
 */
@Component({
  selector: 'app-edit-item-sheet',
  imports: [BottomSheet, QuantityStepper, FormField, FormRoot],
  template: `
    <app-bottom-sheet heading="Edit item" [(open)]="open">
      <form [formRoot]="form" novalidate>
        <div class="field">
          <label for="edit-item-name">Item</label>
          <input
            id="edit-item-name"
            autocomplete="off"
            enterkeyhint="done"
            [formField]="form.name"
          />
          @if (form.name().touched() && form.name().invalid()) {
            <span class="error">{{ form.name().errors()[0].message }}</span>
          }
        </div>

        <div class="quantity-row">
          <span class="title">Quantity</span>
          <app-quantity-stepper [formField]="form.quantity" />
        </div>

        <button type="submit" class="btn btn-primary btn-block" [disabled]="form().submitting()">
          Save changes
        </button>
      </form>
    </app-bottom-sheet>
  `,
  styles: `
    form {
      display: flex;
      flex-direction: column;
      gap: var(--space-lg);
    }
    .quantity-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-md);
    }
    .title {
      font-weight: 500;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditItemSheet {
  private readonly api = inject(ShoppingApi);
  private readonly toasts = inject(Toasts);

  readonly open = model(false);
  readonly listId = input.required<string>();
  /** The item being edited. Null while no item is chosen. */
  readonly item = input<ListItem | null>(null);
  readonly edited = output<void>();

  protected readonly model = signal({ name: '', quantity: QUANTITY_MIN });
  protected readonly form = form(
    this.model,
    (draft) => {
      required(draft.name, { message: 'Type what you need.' });
      maxLength(draft.name, ITEM_NAME_MAX_LENGTH, {
        message: `At most ${ITEM_NAME_MAX_LENGTH} characters.`,
      });
      min(draft.quantity, QUANTITY_MIN);
      max(draft.quantity, QUANTITY_MAX);
    },
    {
      submission: {
        action: async (draft) => {
          const current = this.item();
          if (!current) return undefined;

          const { name, quantity } = draft().value();
          const changes: { name?: string; quantity?: number } = {};
          if (name.trim() !== current.name) changes.name = name.trim();
          if (quantity !== current.quantity) changes.quantity = quantity;

          try {
            if (Object.keys(changes).length > 0) {
              await this.api.editItem(this.listId(), current.itemId, changes);
              this.edited.emit();
            }
            this.open.set(false);
          } catch (error) {
            this.toasts.show(describeError(error));
          }
          return undefined;
        },
      },
    },
  );

  constructor() {
    // Fill the form from the item each time the sheet opens. Only `open` is tracked, so a reload
    // while the sheet is open does not overwrite the user's edits.
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        const current = this.item();
        this.model.set({ name: current?.name ?? '', quantity: current?.quantity ?? QUANTITY_MIN });
        this.form().reset();
      });
    });
  }
}
