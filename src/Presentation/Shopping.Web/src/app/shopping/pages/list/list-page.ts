import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormField, FormRoot, form, maxLength, required } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { LucidePencil, LucidePlus, LucideShoppingCart, LucideUserPlus } from '@lucide/angular';
import { PeopleDirectory } from '../../../core/people/people-directory';
import { Avatar } from '../../../ui/avatar';
import { Toasts } from '../../../ui/toaster';
import {
  ITEM_NAME_MAX_LENGTH,
  boughtItems,
  pendingItems,
  type ListItem,
  type ShoppingList,
} from '../../data/models';
import { injectListLabels } from '../../data/list-labels';
import { describeError } from '../../data/problem';
import { ShoppingApi } from '../../data/shopping-api';
import { ItemRow } from '../../ui/item-row';
import { AddItemSheet } from './add-item-sheet';
import { CloseListSheet } from './close-list-sheet';
import { EditItemSheet } from './edit-item-sheet';
import { RenameListSheet } from './rename-list-sheet';
import { ShareSheet } from './share-sheet';

/** Figma "01 · Current list" and "06 · Empty list". */
@Component({
  selector: 'app-list-page',
  imports: [
    Avatar,
    ItemRow,
    AddItemSheet,
    EditItemSheet,
    RenameListSheet,
    ShareSheet,
    CloseListSheet,
    FormField,
    FormRoot,
    LucidePencil,
    LucidePlus,
    LucideUserPlus,
    LucideShoppingCart,
  ],
  templateUrl: './list-page.html',
  styleUrl: './list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListPage {
  private readonly api = inject(ShoppingApi);
  private readonly router = inject(Router);
  private readonly toasts = inject(Toasts);
  protected readonly people = inject(PeopleDirectory);
  protected readonly labels = injectListLabels();

  /** From the route (`/lists/:listId`), through component input binding. */
  readonly listId = input.required<string>();

  protected readonly list = this.api.listResource(this.listId);
  /** Items with a request on the way, so their buttons wait. */
  protected readonly busyItems = signal<ReadonlySet<string>>(new Set());

  protected readonly addOpen = signal(false);
  protected readonly shareOpen = signal(false);
  protected readonly closeOpen = signal(false);
  protected readonly renameOpen = signal(false);
  protected readonly editOpen = signal(false);
  /** The item the edit sheet is working on. */
  protected readonly editing = signal<ListItem | null>(null);

  protected readonly pending = computed(() =>
    this.list.hasValue() ? pendingItems(this.list.value()) : [],
  );
  protected readonly bought = computed(() =>
    this.list.hasValue() ? boughtItems(this.list.value()) : [],
  );
  protected readonly total = computed(() => this.pending().length + this.bought().length);
  protected readonly progress = computed(() =>
    this.total() === 0 ? 0 : this.bought().length / this.total(),
  );
  protected readonly isOwner = computed(
    () => this.list.hasValue() && this.people.isMe(this.list.value().ownerId),
  );
  protected readonly members = computed(() =>
    this.list.hasValue() ? [this.list.value().ownerId, ...this.list.value().sharedWith] : [],
  );

  /** The add bar: Enter adds the item with quantity 1, the + button opens the sheet for more. */
  protected readonly quick = signal({ name: '' });
  protected readonly quickForm = form(
    this.quick,
    (item) => {
      required(item.name);
      maxLength(item.name, ITEM_NAME_MAX_LENGTH);
    },
    {
      submission: {
        action: async (item) => {
          const name = item.name().value().trim();
          if (!name) return undefined;
          await this.mutate(() => this.api.addItem(this.listId(), name, null));
          this.quick.set({ name: '' });
          item().reset();
          return undefined;
        },
      },
    },
  );

  protected openAddSheet(): void {
    this.addOpen.set(true);
  }

  protected startEdit(item: ListItem): void {
    this.editing.set(item);
    this.editOpen.set(true);
  }

  protected async toggle(item: ListItem): Promise<void> {
    const toBought = item.status === 'Pending';
    // Optimistic: tick it now, the reload after the call confirms it.
    this.patchItem(item.itemId, {
      status: toBought ? 'Bought' : 'Pending',
      boughtBy: toBought ? this.people.me() : null,
    });

    await this.withItemBusy(item.itemId, () =>
      toBought
        ? this.api.markBought(this.listId(), item.itemId)
        : this.api.undoBought(this.listId(), item.itemId),
    );
  }

  protected async remove(item: ListItem): Promise<void> {
    await this.withItemBusy(item.itemId, () => this.api.removeItem(this.listId(), item.itemId));
  }

  protected reload(): void {
    this.list.reload();
  }

  /** After closing, go to the next list of the same owner, which the API opened. */
  protected async onClosed(closed: ShoppingList): Promise<void> {
    try {
      const lists = await this.api.myLists();
      const next = lists.find(
        (list) => list.ownerId === closed.ownerId && list.number === closed.number + 1,
      );
      this.toasts.show(`List #${closed.number} closed.`);
      await this.router.navigate(next ? ['/lists', next.listId] : ['/lists'], { replaceUrl: true });
    } catch (error) {
      this.toasts.show(describeError(error));
      await this.router.navigate(['/lists']);
    }
  }

  private async withItemBusy(itemId: string, action: () => Promise<void>): Promise<void> {
    this.busyItems.update((busy) => new Set(busy).add(itemId));
    try {
      await this.mutate(action);
    } finally {
      this.busyItems.update((busy) => {
        const next = new Set(busy);
        next.delete(itemId);
        return next;
      });
    }
  }

  private async mutate(action: () => Promise<void>): Promise<void> {
    try {
      await action();
    } catch (error) {
      this.toasts.show(describeError(error));
    } finally {
      this.list.reload();
    }
  }

  private patchItem(itemId: string, patch: Partial<ListItem>): void {
    if (!this.list.hasValue()) return;
    this.list.value.update(
      (list) =>
        list && {
          ...list,
          items: list.items.map((item) => (item.itemId === itemId ? { ...item, ...patch } : item)),
        },
    );
  }
}
