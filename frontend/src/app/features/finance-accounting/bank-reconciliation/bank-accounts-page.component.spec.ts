import { BankAccountsPageComponent } from './bank-accounts-page.component';

describe('BankAccountsPageComponent', () => {
  it('is available for bank account setup', () => {
    expect(BankAccountsPageComponent).toBeDefined();
    expect((BankAccountsPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });
});
