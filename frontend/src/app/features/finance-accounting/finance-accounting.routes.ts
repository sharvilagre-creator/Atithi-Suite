import { Routes } from '@angular/router';
import { permissionGuard } from '../../core/guards/permission.guard';

export const FINANCE_ACCOUNTING_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'chart-of-accounts' },
  {
    path: 'account-groups',
    canActivate: [permissionGuard('finance.coa.view')],
    loadComponent: () => import('./account-groups/account-groups-page.component').then(m => m.AccountGroupsPageComponent),
  },
  {
    path: 'chart-of-accounts',
    canActivate: [permissionGuard('finance.coa.view')],
    loadComponent: () => import('./chart-of-accounts/chart-of-accounts-page.component').then(m => m.ChartOfAccountsPageComponent),
  },
  {
    path: 'ledger-mappings',
    canActivate: [permissionGuard('finance.ledger-mapping.view')],
    loadComponent: () => import('./ledger-mappings/ledger-mappings-page.component').then(m => m.LedgerMappingsPageComponent),
  },
  {
    path: 'fiscal-periods',
    canActivate: [permissionGuard('finance.period.view')],
    loadComponent: () => import('./fiscal-periods/fiscal-periods-page.component').then(m => m.FiscalPeriodsPageComponent),
  },
  {
    path: 'posting-rules',
    canActivate: [permissionGuard('finance.posting.view')],
    loadComponent: () => import('./posting-rules/posting-rules-page.component').then(m => m.PostingRulesPageComponent),
  },
  {
    path: 'bank-accounts',
    canActivate: [permissionGuard('finance.bank-recon.view')],
    loadComponent: () => import('./bank-reconciliation/bank-accounts-page.component').then(m => m.BankAccountsPageComponent),
  },
  {
    path: 'posting-queue',
    canActivate: [permissionGuard('finance.posting.view')],
    loadComponent: () => import('./posting-queue/posting-queue-page.component').then(m => m.PostingQueuePageComponent),
  },
  {
    path: 'journals',
    canActivate: [permissionGuard('finance.journal.view')],
    loadComponent: () => import('./journals/journals-page.component').then(m => m.JournalsPageComponent),
  },
  {
    path: 'receivables',
    canActivate: [permissionGuard('finance.receivable.view')],
    loadComponent: () => import('./receivables/receivables-page.component').then(m => m.ReceivablesPageComponent),
  },
  {
    path: 'cash-bank',
    canActivate: [permissionGuard('finance.bank-recon.view')],
    loadComponent: () => import('./cash-bank/cash-bank-page.component').then(m => m.CashBankPageComponent),
  },
  {
    path: 'cashier-closing',
    canActivate: [permissionGuard('finance.cashier.open')],
    loadComponent: () => import('./cashier-closing/cashier-closing-page.component').then(m => m.CashierClosingPageComponent),
  },
  {
    path: 'bank-reconciliation',
    canActivate: [permissionGuard('finance.bank-recon.view')],
    loadComponent: () => import('./bank-reconciliation/bank-reconciliation-page.component').then(m => m.BankReconciliationPageComponent),
  },
  {
    path: 'reports',
    canActivate: [permissionGuard(['finance.report.trial-balance', 'finance.report.general-ledger', 'finance.report.profit-loss', 'finance.report.balance-sheet'])],
    loadComponent: () => import('./reports/finance-reports-page.component').then(m => m.FinanceReportsPageComponent),
  },
  {
    path: 'gst-output-register',
    canActivate: [permissionGuard('finance.tax.view')],
    loadComponent: () => import('./reports/gst-output-register-page.component').then(m => m.GstOutputRegisterPageComponent),
  },
];
