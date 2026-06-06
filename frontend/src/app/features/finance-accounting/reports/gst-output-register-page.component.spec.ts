import { GstOutputRegisterPageComponent } from './gst-output-register-page.component';

describe('GstOutputRegisterPageComponent', () => {
  it('is available for GST output register review', () => {
    expect(GstOutputRegisterPageComponent).toBeDefined();
    expect((GstOutputRegisterPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });
});
