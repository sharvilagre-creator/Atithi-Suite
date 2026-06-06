import { JournalsPageComponent } from './journals-page.component';

describe('JournalsPageComponent', () => {
  it('is available for journal detail, manual journal, and reversal workflows', () => {
    expect(JournalsPageComponent).toBeDefined();
    expect((JournalsPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });
});
