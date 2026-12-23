import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Home',
    loadComponent: () => import('./pages/games.page').then((m) => m.GamesPage),
  },
  { path: '**', redirectTo: '' },
];
