import { Routes } from '@angular/router';
import { GuestCustomerShellComponent } from './guest-customer-shell.component';

export const GUEST_CUSTOMER_ROUTES: Routes = [
  {
    path: '',
    component: GuestCustomerShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'customer-types' },
      {
        path: 'customer-types',
        loadComponent: () => import('./guest-customer-page.component').then(m => m.GuestCustomerPageComponent),
        data: { kind: 'customer-types' },
      },
      {
        path: 'guest-types',
        loadComponent: () => import('./guest-customer-page.component').then(m => m.GuestCustomerPageComponent),
        data: { kind: 'guest-types' },
      },
      {
        path: 'guest-categories',
        loadComponent: () => import('./guest-customer-page.component').then(m => m.GuestCustomerPageComponent),
        data: { kind: 'guest-categories' },
      },
      {
        path: 'document-types',
        loadComponent: () => import('./guest-customer-page.component').then(m => m.GuestCustomerPageComponent),
        data: { kind: 'document-types' },
      },
      {
        path: 'corporate-customers',
        loadComponent: () => import('./guest-customer-page.component').then(m => m.GuestCustomerPageComponent),
        data: { kind: 'corporate-customers' },
      },
    ],
  },
];
