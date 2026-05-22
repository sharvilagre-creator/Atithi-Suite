import { Routes } from '@angular/router';
import { SystemAdministrationShellComponent } from './system-administration-shell.component';

export const SYSTEM_ADMINISTRATION_ROUTES: Routes = [
  {
    path: '',
    component: SystemAdministrationShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'background-jobs' },
      {
        path: 'background-jobs',
        loadComponent: () => import('./background-jobs-page.component').then(m => m.BackgroundJobsPageComponent),
      },
      {
        path: 'audit-logs',
        loadComponent: () => import('./audit-logs-page.component').then(m => m.AuditLogsPageComponent),
      },
      {
        path: 'error-logs',
        loadComponent: () => import('./error-logs-page.component').then(m => m.ErrorLogsPageComponent),
      },
      {
        path: 'failed-notifications',
        loadComponent: () => import('./failed-notifications-page.component').then(m => m.FailedNotificationsPageComponent),
      },
      {
        path: 'failed-payments',
        loadComponent: () => import('./failed-payments-page.component').then(m => m.FailedPaymentsPageComponent),
      },
      {
        path: 'inventory-tools',
        loadComponent: () => import('./inventory-tools-page.component').then(m => m.InventoryToolsPageComponent),
      },
      {
        path: 'data-recalculation-tools',
        loadComponent: () => import('./data-recalculation-tools-page.component').then(m => m.DataRecalculationToolsPageComponent),
      },
      {
        path: 'system-health',
        loadComponent: () => import('./system-health-page.component').then(m => m.SystemHealthPageComponent),
      },
      {
        path: 'readiness-checklists',
        loadComponent: () => import('./readiness-checklists-page.component').then(m => m.ReadinessChecklistsPageComponent),
      },
    ],
  },
];
