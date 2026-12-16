import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import { FormField, FormRoot, email, form, required } from '@angular/forms/signals';
import { PeopleDirectory } from '../../../core/people/people-directory';
import { Avatar } from '../../../ui/avatar';
import { BottomSheet } from '../../../ui/bottom-sheet';
import { Toasts } from '../../../ui/toaster';
import type { ShoppingList } from '../../data/models';
import { describeError } from '../../data/problem';
import { ShoppingApi } from '../../data/shopping-api';

/** Figma "03 · Share list". Only the owner opens it. */
@Component({
  selector: 'app-share-sheet',
  imports: [BottomSheet, Avatar, FormField, FormRoot],
  templateUrl: './share-sheet.html',
  styleUrl: './share-sheet.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShareSheet {
  private readonly api = inject(ShoppingApi);
  private readonly toasts = inject(Toasts);
  protected readonly people = inject(PeopleDirectory);

  readonly open = model(false);
  readonly list = input.required<ShoppingList>();
  readonly title = input('My list');
  readonly changed = output<void>();

  protected readonly removing = signal<string | null>(null);
  protected readonly members = computed(() =>
    this.list().sharedWith.map((userId) => this.people.find(userId)),
  );

  protected readonly model = signal({ email: '' });
  protected readonly form = form(
    this.model,
    (invite) => {
      required(invite.email, { message: 'Type an email address.' });
      email(invite.email, { message: 'That does not look like an email address.' });
    },
    {
      submission: {
        action: async (invite) => {
          const address = invite.email().value().trim();
          try {
            await this.api.share(this.list().listId, address);
            await this.people.remember(address);
            this.model.set({ email: '' });
            invite().reset();
            this.changed.emit();
          } catch (error) {
            this.toasts.show(describeError(error));
          }
          return undefined;
        },
      },
    },
  );

  protected async unshare(address: string, userId: string): Promise<void> {
    this.removing.set(userId);
    try {
      await this.api.unshare(this.list().listId, address);
      this.changed.emit();
    } catch (error) {
      this.toasts.show(describeError(error));
    } finally {
      this.removing.set(null);
    }
  }
}
