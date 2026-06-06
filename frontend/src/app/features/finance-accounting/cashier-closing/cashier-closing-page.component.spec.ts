import { CashierClosingPageComponent } from './cashier-closing-page.component';

describe('CashierClosingPageComponent', () => {
  it('is available for cashier closing and variance approval', () => {
    expect(CashierClosingPageComponent).toBeDefined();
    expect((CashierClosingPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });
});
