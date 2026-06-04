import { Routes } from '@angular/router';
import { permissionGuard } from '../../core/guards/permission.guard';
import { RateInventoryShellComponent } from './rate-inventory-shell.component';
import type { RateInventoryPageKind } from './rate-inventory-page.component';

const ADMIN_MANAGE_PERMISSION = ['admin.manage'] as const;
const DEMAND_CALENDAR_VIEW_PERMISSIONS = ['holiday-calendar.view', 'season.view'] as const;

const page = (kind: RateInventoryPageKind) => ({
  loadComponent: () => import('./rate-inventory-page.component').then(m => m.RateInventoryPageComponent),
  canActivate: [permissionGuard(ADMIN_MANAGE_PERMISSION)],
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
        canActivate: [permissionGuard(DEMAND_CALENDAR_VIEW_PERMISSIONS)],
        loadComponent: () => import('./holiday-season-calendar-page.component').then(m => m.HolidaySeasonCalendarPageComponent),
      },
    ],
  },
];
