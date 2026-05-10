import { Routes } from '@angular/router';
import { SourceChannelsShellComponent } from './source-channels-shell.component';

export const SOURCE_CHANNEL_ROUTES: Routes = [
  {
    path: '',
    component: SourceChannelsShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'booking-sources' },
      {
        path: 'booking-sources',
        loadComponent: () => import('./booking-source-page.component').then(m => m.BookingSourcePageComponent),
      },
      {
        path: 'travel-agents-ota',
        loadComponent: () => import('./travel-agent-page.component').then(m => m.TravelAgentPageComponent),
      },
    ],
  },
];
