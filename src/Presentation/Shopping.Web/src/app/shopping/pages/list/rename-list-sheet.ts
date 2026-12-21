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
import { FormField, FormRoot, form, maxLength, required } from '@angular/forms/signals';
import { BottomSheet } from '../../../ui/bottom-sheet';
import { Toasts } from '../../../ui/toaster';
import { LIST_NAME_MAX_LENGTH, type ShoppingList } from '../../data/models';
import { describeError } from '../../data/problem';
import { ShoppingApi } from '../../data/shopping-api';

/** Renames the list. Any member can do it while the list is open. */
@Component({
  selector: 'app-rename-list-sheet',
  imports: [BottomSheet, FormField, FormRoot],
  template: `
    <app-bottom-sheet heading="Rename list" [(open)]="open">
      <form [formRoot]="form" novalidate>
        <div class="field">
          <label for="list-name">Name</label>
          <input id="list-name" autocomplete="off" enterkeyhint="done" [formField]="form.name" />
          @if (form.name().touched() && form.name().invalid()) {
            <span class="error">{{ form.name().errors()[0].message }}</span>
          }
        </div>

        <button type="submit" class="btn btn-primary btn-block" [disabled]="form().submitting()">
          Save name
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
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RenameListSheet {
  private readonly api = inject(ShoppingApi);
  private readonly toasts = inject(Toasts);

  readonly open = model(false);
  readonly list = input.required<ShoppingList>();
  readonly renamed = output<void>();

  protected readonly model = signal({ name: '' });
  protected readonly form = form(
    this.model,
    (item) => {
      required(item.name, { message: 'Give the list a name.' });
      maxLength(item.name, LIST_NAME_MAX_LENGTH, {
        message: `At most ${LIST_NAME_MAX_LENGTH} characters.`,
      });
    },
    {
      submission: {
        action: async (item) => {
          const name = item().value().name.trim();
          if (!name) return undefined;
          try {
            await this.api.rename(this.list().listId, name);
            this.open.set(false);
            this.renamed.emit();
          } catch (error) {
            this.toasts.show(describeError(error));
          }
          return undefined;
        },
      },
    },
  );

  constructor() {
    // Start from the current name each time the sheet opens. Reading the list is untracked, so a
    // reload while the sheet is open does not wipe what the user is typing.
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        this.model.set({ name: this.list().name });
        this.form().reset();
      });
    });
  }
}
