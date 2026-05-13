import { Routes } from '@angular/router';

export const BILLING_PAYMENTS_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'payments',
  },
  {
    path: 'payments',
    loadComponent: () =>
      import('./payment-collection-page.component').then(m => m.PaymentCollectionPageComponent),
  },
  {
    path: 'history',
    loadComponent: () =>
      import('./payment-history-page.component').then(m => m.PaymentHistoryPageComponent),
  },
  {
    path: 'refunds',
    loadComponent: () =>
      import('./refund-due-page.component').then(m => m.RefundDuePageComponent),
  },
];
