import { inject } from '@angular/core';
import { PeopleDirectory } from '../../core/people/people-directory';
import { boughtItems, pendingItems, type ListItem, type ShoppingList } from './models';

const dateFormat = new Intl.DateTimeFormat(undefined, {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
});

/** Words shown for lists and items, which depend on who is looking. */
export function injectListLabels() {
  const people = inject(PeopleDirectory);

  return {
    /** The list's own name, e.g. "Weekly shop". New lists start as "My List". */
    title(list: ShoppingList): string {
      return list.name;
    },

    /** Whose list it is, or null for the signed-in user's own list. */
    ownerLine(list: ShoppingList): string | null {
      if (people.isMe(list.ownerId)) return null;
      const owner = people.displayName(list.ownerId);
      return owner === 'Member' ? 'Shared list' : `${owner}’s list`;
    },

    /** "#12 · 4 to buy · 2 bought", leaving out zero counts other than "to buy". */
    summary(list: ShoppingList): string {
      const parts = [`#${list.number}`, `${pendingItems(list).length} to buy`];
      const bought = boughtItems(list).length;
      if (bought > 0) parts.push(`${bought} bought`);
      return parts.join(' · ');
    },

    /** "Closed 3 Dec 2026 · Corner Market", or just the date when no store was given. */
    closedLine(list: ShoppingList): string {
      const closed = list.closedAt
        ? `Closed ${dateFormat.format(new Date(list.closedAt))}`
        : 'Closed';
      return list.store ? `${closed} · ${list.store}` : closed;
    },

    itemMeta(item: ListItem): string {
      return item.status === 'Bought' && item.boughtBy
        ? `Bought by ${people.displayName(item.boughtBy)}`
        : `Added by ${people.displayName(item.addedBy)}`;
    },
  };
}
