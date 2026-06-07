import { Routes } from '@angular/router';
import { permissionGuard } from '../../core/guards/permission.guard';

export const HOUSEKEEPING_MAINTENANCE_LINEN_ROUTES: Routes = [
  {
    path: 'housekeeping-maintenance/linen-dashboard',
    canActivate: [permissionGuard('linen.dashboard.view')],
    loadComponent: () => import('./linen-dashboard-page.component').then(m => m.LinenDashboardPageComponent),
  },
  {
    path: 'housekeeping-maintenance/linen-items',
    canActivate: [permissionGuard(['linen.item.view', 'linen.item.manage'])],
    loadComponent: () => import('./linen-item-master-page.component').then(m => m.LinenItemMasterPageComponent),
  },
  {
    path: 'housekeeping-maintenance/linen-locations',
    canActivate: [permissionGuard(['linen.location.view', 'linen.location.manage'])],
    loadComponent: () => import('./linen-location-master-page.component').then(m => m.LinenLocationMasterPageComponent),
  },
  {
    path: 'housekeeping-maintenance/linen-stock-balances',
    canActivate: [permissionGuard(['linen.stock.view', 'linen.stock.adjust'])],
    loadComponent: () => import('./linen-stock-balance-page.component').then(m => m.LinenStockBalancePageComponent),
  },
  {
    path: 'housekeeping-maintenance/dirty-linen-collections',
    canActivate: [permissionGuard(['linen.dirty-collection.view', 'linen.dirty-collection.create'])],
    loadComponent: () => import('./dirty-linen-collection-page.component').then(m => m.DirtyLinenCollectionPageComponent),
  },
  {
    path: 'housekeeping-maintenance/laundry-outwards',
    canActivate: [permissionGuard(['linen.laundry-outward.view', 'linen.laundry-outward.create'])],
    loadComponent: () => import('./laundry-outward-page.component').then(m => m.LaundryOutwardPageComponent),
  },
  {
    path: 'housekeeping-maintenance/laundry-inwards',
    canActivate: [permissionGuard(['linen.laundry-inward.view', 'linen.laundry-inward.create'])],
    loadComponent: () => import('./laundry-inward-page.component').then(m => m.LaundryInwardPageComponent),
  },
  {
    path: 'housekeeping-maintenance/linen-issues',
    canActivate: [permissionGuard(['linen.issue.view', 'linen.issue.create'])],
    loadComponent: () => import('./linen-issue-page.component').then(m => m.LinenIssuePageComponent),
  },
  {
    path: 'housekeeping-maintenance/linen-damage-loss',
    canActivate: [permissionGuard(['linen.damage-loss.view', 'linen.damage-loss.create', 'linen.damage-loss.approve'])],
    loadComponent: () => import('./linen-damage-loss-page.component').then(m => m.LinenDamageLossPageComponent),
  },
  {
    path: 'housekeeping-maintenance/linen-reports',
    canActivate: [permissionGuard('linen.report.view')],
    loadComponent: () => import('./linen-reports-page.component').then(m => m.LinenReportsPageComponent),
  },
];
