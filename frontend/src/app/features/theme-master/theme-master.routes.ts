import { Routes } from '@angular/router';

export const THEME_MASTER_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'themes' },
  {
    path: 'themes',
    loadComponent: () => import('./theme-master-page.component').then(m => m.ThemeMasterPageComponent),
  },
];
