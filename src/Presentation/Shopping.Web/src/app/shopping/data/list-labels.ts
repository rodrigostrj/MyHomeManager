import { inject } from '@angular/core';
import { PeopleDirectory } from '../../core/people/people-directory';
import { boughtItems, pendingItems, type ListItem, type ShoppingList } from './models';

/** Words shown for lists and items, which depend on who is looking. */
export function injectListLabels() {
  const people = inject(PeopleDirectory);

  return {
    title(list: ShoppingList): string {
      if (people.isMe(list.ownerId)) return 'My list';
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

    itemMeta(item: ListItem): string {
      return item.status === 'Bought' && item.boughtBy
        ? `Bought by ${people.displayName(item.boughtBy)}`
        : `Added by ${people.displayName(item.addedBy)}`;
    },
  };
}
