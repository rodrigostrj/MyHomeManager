import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, type Signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { injectConfig } from '../../core/config/app-config';
import type { ShoppingList } from './models';

/**
 * The Shopping API (src/Presentation/Shopping.Api). Reads are signal resources; commands are
 * promises, because the API answers them with 204 and the caller reloads the list afterwards.
 */
@Injectable({ providedIn: 'root' })
export class ShoppingApi {
  private readonly http = inject(HttpClient);
  private readonly config = injectConfig();

  private url(path: string): string {
    return `${this.config().apiBaseUrl}${path}`;
  }

  /** Every open list the user owns or was given access to. Call from an injection context. */
  myListsResource() {
    return httpResource<ShoppingList[]>(() => this.url('/me/lists'), { defaultValue: [] });
  }

  /** One list, reloaded whenever the id changes. Call from an injection context. */
  listResource(listId: Signal<string | undefined>) {
    return httpResource<ShoppingList>(() => {
      const id = listId();
      return id ? this.url(`/lists/${id}`) : undefined;
    });
  }

  /** Opens the user's own list if they have none, and returns it. */
  openMyList(): Promise<ShoppingList> {
    return firstValueFrom(this.http.post<ShoppingList>(this.url('/me/shopping-list'), null));
  }

  myLists(): Promise<ShoppingList[]> {
    return firstValueFrom(this.http.get<ShoppingList[]>(this.url('/me/lists')));
  }

  addItem(listId: string, name: string, quantity: number | null): Promise<void> {
    return this.command(`/lists/${listId}/items`, { name, quantity });
  }

  removeItem(listId: string, itemId: string): Promise<void> {
    return this.command(`/lists/${listId}/items/${itemId}/remove`);
  }

  markBought(listId: string, itemId: string): Promise<void> {
    return this.command(`/lists/${listId}/items/${itemId}/bought`);
  }

  undoBought(listId: string, itemId: string): Promise<void> {
    return this.command(`/lists/${listId}/items/${itemId}/undo-bought`);
  }

  close(listId: string, store: string | null): Promise<void> {
    return this.command(`/lists/${listId}/close`, { store });
  }

  share(listId: string, email: string): Promise<void> {
    return this.command(`/lists/${listId}/share`, { email });
  }

  unshare(listId: string, email: string): Promise<void> {
    return this.command(`/lists/${listId}/unshare`, { email });
  }

  private async command(path: string, body: unknown = null): Promise<void> {
    await firstValueFrom(this.http.post<void>(this.url(path), body));
  }
}
