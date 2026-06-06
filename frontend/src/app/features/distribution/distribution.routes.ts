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
    path: 'ota-go-live-readiness',
    canActivate: [permissionGuard('ota.go-live.view')],
    loadComponent: () =>
      import('./ota-go-live-readiness-page.component').then(m => m.OtaGoLiveReadinessPageComponent),
  },
  {
    path: 'ota-certification-checklist',
    canActivate: [permissionGuard('ota.go-live.view')],
    loadComponent: () =>
      import('./ota-certification-checklist-page.component').then(m => m.OtaCertificationChecklistPageComponent),
  },
  {
    path: 'ota-test-scenarios',
    canActivate: [permissionGuard('ota.test-scenario.view')],
    loadComponent: () =>
      import('./ota-test-scenarios-page.component').then(m => m.OtaTestScenariosPageComponent),
  },
  {
    path: 'ota-connection-health',
    canActivate: [permissionGuard('ota.health.view')],
    loadComponent: () =>
      import('./ota-connection-health-page.component').then(m => m.OtaConnectionHealthPageComponent),
  },
  {
    path: 'ota-monitoring-dashboard',
    canActivate: [permissionGuard('ota.monitoring.view')],
    loadComponent: () =>
      import('./ota-monitoring-dashboard-page.component').then(m => m.OtaMonitoringDashboardPageComponent),
  },
  {
    path: 'ota-settlement-dashboard',
    canActivate: [permissionGuard('ota-settlement.dashboard.view')],
    loadComponent: () =>
      import('./ota-settlement-dashboard-page.component').then(m => m.OtaSettlementDashboardPageComponent),
  },
  {
    path: 'ota-settlement-import',
    canActivate: [permissionGuard('ota-settlement.import')],
    loadComponent: () => import('./ota-settlement-import-page.component').then(m => m.OtaSettlementImportPageComponent),
  },
  {
    path: 'ota-settlement-workbench',
    canActivate: [permissionGuard('ota-settlement.batch.view')],
    loadComponent: () =>
      import('./ota-settlement-workbench-page.component').then(m => m.OtaSettlementWorkbenchPageComponent),
  },
  {
    path: 'ota-settlement-batches/:batchId',
    canActivate: [permissionGuard('ota-settlement.batch.view')],
    loadComponent: () => import('./ota-settlement-detail-page.component').then(m => m.OtaSettlementDetailPageComponent),
  },
  {
    path: 'ota-settlement-lines/:lineId',
    canActivate: [permissionGuard('ota-settlement.batch.view')],
    loadComponent: () => import('./ota-settlement-detail-page.component').then(m => m.OtaSettlementDetailPageComponent),
  },
  {
    path: 'ota-settlement-bank-match',
    canActivate: [permissionGuard('ota-settlement.bank-match')],
    loadComponent: () =>
      import('./ota-settlement-bank-match-page.component').then(m => m.OtaSettlementBankMatchPageComponent),
  },
  {
    path: 'ota-settlement-disputes',
    canActivate: [permissionGuard('ota-settlement.batch.view')],
    loadComponent: () =>
      import('./ota-settlement-disputes-page.component').then(m => m.OtaSettlementDisputesPageComponent),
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
