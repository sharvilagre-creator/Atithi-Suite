import { Routes } from '@angular/router';
import { CommunicationShellComponent } from './communication-shell.component';

export const COMMUNICATION_ROUTES: Routes = [
  {
    path: '',
    component: CommunicationShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'notification-templates' },
      {
        path: 'notification-templates',
        loadComponent: () => import('./notification-template-page.component').then(m => m.NotificationTemplatePageComponent),
      },
    ],
  },
];
