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
    path: 'folios',
    loadComponent: () =>
      import('./guest-folio-list-page.component').then(m => m.GuestFolioListPageComponent),
  },
  {
    path: 'folios/:bookingId',
    loadComponent: () =>
      import('./guest-folio-detail-page.component').then(m => m.GuestFolioDetailPageComponent),
  },
  {
    path: 'invoices',
    loadComponent: () =>
      import('./invoice-list-page.component').then(m => m.InvoiceListPageComponent),
  },
  {
    path: 'invoices/:invoiceId/view',
    loadComponent: () =>
      import('./invoice-view-page.component').then(m => m.InvoiceViewPageComponent),
  },
  {
    path: 'post-charges',
    loadComponent: () =>
      import('./post-extra-charge-page.component').then(m => m.PostExtraChargePageComponent),
  },
  {
    path: 'charge-types',
    loadComponent: () =>
      import('./charge-type-master-page.component').then(m => m.ChargeTypeMasterPageComponent),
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
