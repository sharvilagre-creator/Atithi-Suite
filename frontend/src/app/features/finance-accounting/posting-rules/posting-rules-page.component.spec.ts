import { PostingRulesPageComponent } from './posting-rules-page.component';

describe('PostingRulesPageComponent', () => {
  it('is available for posting rule validation and testing', () => {
    expect(PostingRulesPageComponent).toBeDefined();
    expect((PostingRulesPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });
});
