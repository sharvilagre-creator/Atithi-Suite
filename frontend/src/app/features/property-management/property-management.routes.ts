import { Routes } from '@angular/router';
import { PropertyManagementShellComponent } from './property-management-shell.component';

export const PROPERTY_MANAGEMENT_ROUTES: Routes = [
  {
    path: '',
    component: PropertyManagementShellComponent,
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () =>
          import('./hotels/hotel-list.component').then(m => m.HotelListComponent),
      },
      {
        path: 'add',
        loadComponent: () =>
          import('./hotels/hotel-wizard.component').then(m => m.HotelWizardComponent),
      },
      {
        path: ':id/edit',
        loadComponent: () =>
          import('./hotels/hotel-wizard.component').then(m => m.HotelWizardComponent),
      },
    ],
  },
];
