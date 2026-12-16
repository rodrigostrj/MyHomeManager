import { inject } from '@angular/core';
import { Router, type CanActivateFn } from '@angular/router';
import { Toasts } from '../../ui/toaster';
import { ShoppingApi } from '../data/shopping-api';
import { describeError } from '../data/problem';

/**
 * The home route. Opens the user's own list if they have none yet (the API does that on
 * POST /me/shopping-list) and goes straight to it.
 */
export const myListGuard: CanActivateFn = async () => {
  // Inject everything before the first await: the injection context ends there.
  const router = inject(Router);
  const api = inject(ShoppingApi);
  const toasts = inject(Toasts);

  try {
    const list = await api.openMyList();
    return router.createUrlTree(['/lists', list.listId]);
  } catch (error) {
    toasts.show(describeError(error));
    return router.createUrlTree(['/lists']);
  }
};
