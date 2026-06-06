import { PostingQueuePageComponent } from './posting-queue-page.component';

describe('PostingQueuePageComponent', () => {
  it('is available for failed posting and retry workflows', () => {
    expect(PostingQueuePageComponent).toBeDefined();
    expect((PostingQueuePageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });
});
