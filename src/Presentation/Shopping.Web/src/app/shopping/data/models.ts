export type ListStatus = 'Open' | 'Closed';

/** Mirrors `ListResult` and `ListItemResult` in Shopping.Application (camelCase JSON). */
export interface ShoppingList {
  listId: string;
  name: string;
  number: number;
  ownerId: string;
  status: ListStatus;
  openedAt: string;
  closedAt: string | null;
  store: string | null;
  sharedWith: string[];
  items: ListItem[];
}

export type ItemStatus = 'Pending' | 'Bought';

export interface ListItem {
  itemId: string;
  name: string;
  quantity: number;
  status: ItemStatus;
  addedBy: string;
  boughtBy: string | null;
}

export const LIST_NAME_MAX_LENGTH = 60;
export const ITEM_NAME_MAX_LENGTH = 100;
export const STORE_MAX_LENGTH = 100;
export const QUANTITY_MIN = 1;
export const QUANTITY_MAX = 100;

export const pendingItems = (list: ShoppingList) =>
  list.items.filter((item) => item.status === 'Pending');
export const boughtItems = (list: ShoppingList) =>
  list.items.filter((item) => item.status === 'Bought');
