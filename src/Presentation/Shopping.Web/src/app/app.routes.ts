import type { Routes } from '@angular/router';
import { signedInGuard, signedOutGuard } from './core/auth/auth.guard';
import { myListGuard } from './shopping/pages/my-list.guard';

export const routes: Routes = [
  {
    path: 'sign-in',
    title: 'Sign in · MyHomeManager',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./sign-in/sign-in-page').then((m) => m.SignInPage),
  },
  {
    path: 'auth/callback',
    loadComponent: () => import('./sign-in/auth-callback-page').then((m) => m.AuthCallbackPage),
  },
  {
    path: '',
    canActivate: [signedInGuard],
    loadComponent: () => import('./shell').then((m) => m.Shell),
    children: [
      // Home: the user's own open list (opened on first visit).
      { path: '', pathMatch: 'full', canActivate: [myListGuard], children: [] },
      {
        path: 'lists',
        title: 'Lists · MyHomeManager',
        loadComponent: () => import('./shopping/pages/lists/lists-page').then((m) => m.ListsPage),
      },
      {
        path: 'lists/:listId',
        title: 'List · MyHomeManager',
        loadComponent: () => import('./shopping/pages/list/list-page').then((m) => m.ListPage),
      },
      {
        path: 'history',
        title: 'History · MyHomeManager',
        loadComponent: () =>
          import('./shopping/pages/history/history-page').then((m) => m.HistoryPage),
      },
      {
        path: 'history/:listId',
        title: 'History · MyHomeManager',
        loadComponent: () =>
          import('./shopping/pages/history/history-list-page').then((m) => m.HistoryListPage),
      },
      {
        path: 'account',
        title: 'Account · MyHomeManager',
        loadComponent: () => import('./account/account-page').then((m) => m.AccountPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
