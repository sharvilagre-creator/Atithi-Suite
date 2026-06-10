import { Routes } from '@angular/router';
import { permissionGuard } from '../../core/guards/permission.guard';
import { CommunicationShellComponent } from './communication-shell.component';

export const COMMUNICATION_ROUTES: Routes = [
  {
    path: '',
    component: CommunicationShellComponent,
    canActivate: [permissionGuard(['notification.manage', 'notification.push-devices.manage', 'notification.preferences.manage'])],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () => import('./notification-dashboard-page.component').then(m => m.NotificationDashboardPageComponent),
      },
      {
        path: 'inbox',
        loadComponent: () => import('./notification-inbox-page.component').then(m => m.NotificationInboxPageComponent),
      },
      {
        path: 'templates',
        loadComponent: () => import('./notification-template-page.component').then(m => m.NotificationTemplatePageComponent),
      },
      {
        path: 'reminders',
        loadComponent: () => import('./notification-reminders-page.component').then(m => m.NotificationRemindersPageComponent),
      },
      {
        path: 'in-app-notifications',
        loadComponent: () => import('./in-app-notifications-page.component').then(m => m.InAppNotificationsPageComponent),
      },
      {
        path: 'queue',
        loadComponent: () => import('./notification-queue-page.component').then(m => m.NotificationQueuePageComponent),
      },
      {
        path: 'logs',
        loadComponent: () => import('./notification-logs-page.component').then(m => m.NotificationLogsPageComponent),
      },
      {
        path: 'manual-send',
        loadComponent: () => import('./manual-send-page.component').then(m => m.ManualSendPageComponent),
      },
      {
        path: 'provider-settings',
        loadComponent: () => import('./provider-settings-page.component').then(m => m.ProviderSettingsPageComponent),
      },
      {
        path: 'push-devices',
        canActivate: [permissionGuard(['notification.push-devices.manage', 'notification.manage'])],
        loadComponent: () => import('./push-devices-page.component').then(m => m.PushDevicesPageComponent),
      },
      {
        path: 'rules',
        loadComponent: () => import('./notification-rules-page.component').then(m => m.NotificationRulesPageComponent),
      },
      { path: 'notification-templates', pathMatch: 'full', redirectTo: 'templates' },
      { path: 'notification-queue', pathMatch: 'full', redirectTo: 'queue' },
      { path: 'notification-logs', pathMatch: 'full', redirectTo: 'logs' },
    ],
  },
];
