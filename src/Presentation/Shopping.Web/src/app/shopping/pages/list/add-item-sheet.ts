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
import { Toasts } from '../../../ui/toaster';
import { BottomSheet } from '../../../ui/bottom-sheet';
import { QuantityStepper } from '../../../ui/quantity-stepper';
import { ITEM_NAME_MAX_LENGTH, QUANTITY_MAX, QUANTITY_MIN } from '../../data/models';
import { describeError } from '../../data/problem';
import { ShoppingApi } from '../../data/shopping-api';

/** Figma "02 · Add item": name and quantity. */
@Component({
  selector: 'app-add-item-sheet',
  imports: [BottomSheet, QuantityStepper, FormField, FormRoot],
  template: `
    <app-bottom-sheet heading="Add item" [(open)]="open">
      <form [formRoot]="form" novalidate>
        <div class="field">
          <label for="add-item-name">Item</label>
          <input
            id="add-item-name"
            autocomplete="off"
            enterkeyhint="done"
            [formField]="form.name"
          />
          @if (form.name().touched() && form.name().invalid()) {
            <span class="error">{{ form.name().errors()[0].message }}</span>
          }
        </div>

        <div class="quantity-row">
          <div class="text">
            <span class="title">Quantity</span>
            <span class="hint"
              >1 to 100. Adding an item that is already on the list increases its quantity.</span
            >
          </div>
          <app-quantity-stepper [formField]="form.quantity" />
        </div>

        <button type="submit" class="btn btn-primary btn-block" [disabled]="form().submitting()">
          Add to list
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
      gap: var(--space-md);
    }
    .text {
      display: flex;
      flex: 1;
      flex-direction: column;
      gap: 2px;
    }
    .title {
      font-weight: 500;
    }
    .hint {
      font-size: 13px;
      color: var(--color-text-muted);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AddItemSheet {
  private readonly api = inject(ShoppingApi);
  private readonly toasts = inject(Toasts);

  readonly open = model(false);
  readonly listId = input.required<string>();
  /** What the user had typed in the add bar. */
  readonly initialName = input('');
  readonly added = output<void>();

  protected readonly model = signal({ name: '', quantity: 1 });
  protected readonly form = form(
    this.model,
    (item) => {
      required(item.name, { message: 'Type what you need.' });
      maxLength(item.name, ITEM_NAME_MAX_LENGTH, {
        message: `At most ${ITEM_NAME_MAX_LENGTH} characters.`,
      });
      min(item.quantity, QUANTITY_MIN);
      max(item.quantity, QUANTITY_MAX);
    },
    {
      submission: {
        action: async (item) => {
          try {
            const { name, quantity } = item().value();
            await this.api.addItem(this.listId(), name.trim(), quantity);
            this.added.emit();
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
    // Start fresh each time the sheet opens.
    effect(() => {
      if (!this.open()) return;
      const name = this.initialName();
      untracked(() => {
        this.model.set({ name, quantity: 1 });
        this.form().reset();
      });
    });
  }
}
