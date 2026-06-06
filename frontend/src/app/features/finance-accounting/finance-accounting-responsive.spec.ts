import { FINANCE_ACCOUNTING_ROUTE_PERMISSIONS, routes } from '../../app.routes';
import { FINANCE_ACCOUNTING_ROUTES } from './finance-accounting.routes';

describe('finance accounting routing and responsive surface', () => {
  it('registers finance accounting under admin and owner shells', () => {
    const owner = routes.find(route => route.path === 'owner');
    const admin = routes.find(route => route.path === 'admin');

    expect(owner?.children?.some(route => route.path === 'finance-accounting')).toBe(true);
    expect(admin?.children?.some(route => route.path === 'finance-accounting')).toBe(true);
  });

  it('allows every finance child permission through the parent route guard', () => {
    const expectedPermissions = [
      'finance.coa.view',
      'finance.ledger-mapping.view',
      'finance.period.view',
      'finance.posting.view',
      'finance.journal.view',
      'finance.receivable.view',
      'finance.bank-recon.view',
      'finance.cashier.open',
      'finance.tax.view',
      'finance.report.trial-balance',
      'finance.report.general-ledger',
      'finance.report.profit-loss',
      'finance.report.balance-sheet',
    ];

    expectedPermissions.forEach(permission => {
      expect(FINANCE_ACCOUNTING_ROUTE_PERMISSIONS).toContain(permission);
    });
  });

  it('keeps all finance page routes lazy and permission guarded', () => {
    const paths = FINANCE_ACCOUNTING_ROUTES.map(route => route.path);

    expect(paths).toContain('chart-of-accounts');
    expect(paths).toContain('account-groups');
    expect(paths).toContain('ledger-mappings');
    expect(paths).toContain('fiscal-periods');
    expect(paths).toContain('posting-rules');
    expect(paths).toContain('posting-queue');
    expect(paths).toContain('journals');
    expect(paths).toContain('receivables');
    expect(paths).toContain('cash-bank');
    expect(paths).toContain('cashier-closing');
    expect(paths).toContain('bank-reconciliation');
    expect(paths).toContain('reports');
    expect(paths).toContain('gst-output-register');
    expect(FINANCE_ACCOUNTING_ROUTES.filter(route => route.path && route.path !== '').every(route => route.canActivate?.length)).toBe(true);
  });
});
