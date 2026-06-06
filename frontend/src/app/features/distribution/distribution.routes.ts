import { Routes } from '@angular/router';
import { permissionGuard } from '../../core/guards/permission.guard';

export const DISTRIBUTION_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'ota-dashboard',
  },
  {
    path: 'ota-dashboard',
    canActivate: [permissionGuard('ota.error.view')],
    loadComponent: () => import('./ota-dashboard-page.component').then(m => m.OtaDashboardPageComponent),
  },
  {
    path: 'ota-connections',
    canActivate: [permissionGuard('ota.connection.view')],
    loadComponent: () => import('./ota-connections-page.component').then(m => m.OtaConnectionsPageComponent),
  },
  {
    path: 'ota-mappings',
    canActivate: [permissionGuard('ota.mapping.view')],
    loadComponent: () => import('./ota-mapping-page.component').then(m => m.OtaMappingPageComponent),
  },
  {
    path: 'ota-sync',
    canActivate: [permissionGuard('ota.sync.view')],
    loadComponent: () => import('./ota-sync-logs-page.component').then(m => m.OtaSyncLogsPageComponent),
  },
  {
    path: 'ota-ari-monitor',
    canActivate: [permissionGuard('ota.ari.monitor.view')],
    loadComponent: () => import('./ota-sync-monitor-page.component').then(m => m.OtaSyncMonitorPageComponent),
  },
  {
    path: 'ota-ari-matrix',
    canActivate: [permissionGuard('ota.ari.matrix.view')],
    loadComponent: () => import('./ota-ari-matrix-page.component').then(m => m.OtaAriMatrixPageComponent),
  },
  {
    path: 'ota-imports',
    canActivate: [permissionGuard('ota.import.view')],
    loadComponent: () => import('./ota-imports-page.component').then(m => m.OtaImportsPageComponent),
  },
  {
    path: 'ota-modifications',
    canActivate: [permissionGuard('ota.modification.view')],
    loadComponent: () => import('./ota-modifications-page.component').then(m => m.OtaModificationsPageComponent),
  },
  {
    path: 'ota-modifications/:reviewId',
    canActivate: [permissionGuard('ota.modification.view')],
    loadComponent: () => import('./ota-modification-detail-page.component').then(m => m.OtaModificationDetailPageComponent),
  },
  {
    path: 'ota-error-center',
    canActivate: [permissionGuard('ota.error.view')],
    loadComponent: () => import('./ota-error-center-page.component').then(m => m.OtaErrorCenterPageComponent),
  },
  {
    path: 'agoda-health',
    canActivate: [permissionGuard('ota.agoda.health.view')],
    loadComponent: () => import('./ota-dashboard-page.component').then(m => m.OtaDashboardPageComponent),
  },
  {
    path: 'expedia-health',
    canActivate: [permissionGuard('ota.expedia.health.view')],
    loadComponent: () => import('./expedia-health-page.component').then(m => m.ExpediaHealthPageComponent),
  },
  {
    path: 'go-mmt-health',
    canActivate: [permissionGuard('ota.go-mmt.health.view')],
    loadComponent: () => import('./go-mmt-health-page.component').then(m => m.GoMmtHealthPageComponent),
  },
  {
    path: 'go-mmt-payment-settlement',
    canActivate: [permissionGuard('ota.go-mmt.settlement.manage')],
    loadComponent: () =>
      import('./go-mmt-payment-settlement-page.component').then(m => m.GoMmtPaymentSettlementPageComponent),
  },
  {
    path: 'go-mmt-gst-invoice-upload',
    canActivate: [permissionGuard('ota.go-mmt.invoice.manage')],
    loadComponent: () =>
      import('./go-mmt-gst-invoice-upload-page.component').then(m => m.GoMmtGstInvoiceUploadPageComponent),
  },
];
