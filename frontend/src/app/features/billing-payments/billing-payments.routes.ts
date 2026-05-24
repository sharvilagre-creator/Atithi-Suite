import { Routes } from '@angular/router';
import { permissionGuard } from '../../core/guards/permission.guard';

export const BILLING_PAYMENTS_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'payments',
  },
  {
    path: 'payments',
    canActivate: [permissionGuard('payment.collect')],
    loadComponent: () =>
      import('./payment-collection-page.component').then(m => m.PaymentCollectionPageComponent),
  },
  {
    path: 'folios',
    canActivate: [permissionGuard('booking.view')],
    loadComponent: () =>
      import('./guest-folio-list-page.component').then(m => m.GuestFolioListPageComponent),
  },
  {
    path: 'folios/:bookingId',
    canActivate: [permissionGuard('booking.view')],
    loadComponent: () =>
      import('./guest-folio-detail-page.component').then(m => m.GuestFolioDetailPageComponent),
  },
  {
    path: 'invoices',
    canActivate: [permissionGuard('checkout.perform')],
    loadComponent: () =>
      import('./invoice-list-page.component').then(m => m.InvoiceListPageComponent),
  },
  {
    path: 'invoices/:invoiceId/view',
    canActivate: [permissionGuard('checkout.perform')],
    loadComponent: () =>
      import('./invoice-view-page.component').then(m => m.InvoiceViewPageComponent),
  },
  {
    path: 'post-charges',
    canActivate: [permissionGuard('folio.post-charge')],
    loadComponent: () =>
      import('./post-extra-charge-page.component').then(m => m.PostExtraChargePageComponent),
  },
  {
    path: 'charge-types',
    canActivate: [permissionGuard('admin.manage')],
    loadComponent: () =>
      import('./charge-type-master-page.component').then(m => m.ChargeTypeMasterPageComponent),
  },
  {
    path: 'history',
    canActivate: [permissionGuard('payment.collect')],
    loadComponent: () =>
      import('./payment-history-page.component').then(m => m.PaymentHistoryPageComponent),
  },
  {
    path: 'refunds',
    canActivate: [permissionGuard('payment.refund')],
    loadComponent: () =>
      import('./refund-due-page.component').then(m => m.RefundDuePageComponent),
  },
  {
    path: 'online-payment-sessions',
    canActivate: [permissionGuard('payment-gateway.session.view')],
    loadComponent: () =>
      import('./online-payment-sessions-page.component').then(m => m.OnlinePaymentSessionsPageComponent),
  },
  {
    path: 'gateway-events',
    canActivate: [permissionGuard('payment-gateway.event.view')],
    loadComponent: () =>
      import('./payment-gateway-events-page.component').then(m => m.PaymentGatewayEventsPageComponent),
  },
  {
    path: 'gateway-settings',
    canActivate: [permissionGuard('payment-gateway.settings.view')],
    loadComponent: () =>
      import('./payment-gateway-settings-page.component').then(m => m.PaymentGatewaySettingsPageComponent),
  },
];
