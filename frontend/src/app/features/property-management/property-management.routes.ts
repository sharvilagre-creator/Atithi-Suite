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
        path: 'view-buildings',
        loadComponent: () =>
          import('./hotels/building-list.component').then(m => m.BuildingListComponent),
      },
      {
        path: 'floors',
        loadComponent: () =>
          import('./hotels/floor-list.component').then(m => m.PropertyFloorListComponent),
      },
      {
        path: 'operational-settings',
        loadComponent: () =>
          import('./hotels/operational-settings.component').then(
            m => m.OperationalSettingsComponent
          ),
      },
      {
        path: 'booking-policy-settings',
        loadComponent: () =>
          import('./hotels/booking-policy-settings.component').then(
            m => m.BookingPolicySettingsComponent
          ),
      },
      {
        path: ':id/edit',
        loadComponent: () =>
          import('./hotels/hotel-wizard.component').then(m => m.HotelWizardComponent),
      },
    ],
  },
];
