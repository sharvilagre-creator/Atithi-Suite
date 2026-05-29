import { Routes } from '@angular/router';
import { RateInventoryShellComponent } from './rate-inventory-shell.component';
import type { RateInventoryPageKind } from './rate-inventory-page.component';

const page = (kind: RateInventoryPageKind) => ({
  loadComponent: () => import('./rate-inventory-page.component').then(m => m.RateInventoryPageComponent),
  data: { kind },
});

export const RATE_INVENTORY_ROUTES: Routes = [
  {
    path: '',
    component: RateInventoryShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'meal-plans' },
      { path: 'meal-plans', ...page('meal-plans') },
      { path: 'cancellation-policies', ...page('cancellation-policies') },
      { path: 'rate-plans', ...page('rate-plans') },
      { path: 'tax-profiles', ...page('tax-profiles') },
      { path: 'room-rate-calendar', ...page('room-rate-calendar') },
      { path: 'room-inventory-calendar', ...page('room-inventory-calendar') },
      {
        path: 'holiday-season-calendar',
        loadComponent: () => import('./holiday-season-calendar-page.component').then(m => m.HolidaySeasonCalendarPageComponent),
      },
    ],
  },
];
