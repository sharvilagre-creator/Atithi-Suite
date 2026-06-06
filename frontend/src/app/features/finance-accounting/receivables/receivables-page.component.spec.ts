import { ReceivablesPageComponent } from './receivables-page.component';

describe('ReceivablesPageComponent', () => {
  it('is available for receivable ledger and ageing workflows', () => {
    expect(ReceivablesPageComponent).toBeDefined();
    expect((ReceivablesPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });
});
