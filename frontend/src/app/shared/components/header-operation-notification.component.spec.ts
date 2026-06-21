import { TestBed } from '@angular/core/testing';
import { HeaderOperationNotificationComponent } from './header-operation-notification.component';
import { HeaderOperationNotificationService } from './header-operation-notification.service';

describe('HeaderOperationNotificationComponent', () => {
  it('renders header operation notifications and allows dismissing them', () => {
    TestBed.configureTestingModule({
      imports: [HeaderOperationNotificationComponent],
    });
    const fixture = TestBed.createComponent(HeaderOperationNotificationComponent);
    const service = TestBed.inject(HeaderOperationNotificationService);

    service.success('Booking changes saved.', 0);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Booking changes saved.');
    expect(fixture.nativeElement.querySelector('.header-operation-notice')).not.toBeNull();

    (fixture.nativeElement.querySelector('button[aria-label="Close message"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(service.notification()).toBeNull();
    expect(fixture.nativeElement.querySelector('.header-operation-notice')).toBeNull();
  });

  it('auto-dismisses notifications after the configured duration', () => {
    vi.useFakeTimers();
    try {
      TestBed.configureTestingModule({
        imports: [HeaderOperationNotificationComponent],
      });
      const fixture = TestBed.createComponent(HeaderOperationNotificationComponent);
      const service = TestBed.inject(HeaderOperationNotificationService);

      service.deleted('Record deleted.', 3500);
      fixture.detectChanges();

      expect(fixture.nativeElement.textContent).toContain('Record deleted.');
      expect(fixture.nativeElement.querySelector('.header-operation-notice--delete')).not.toBeNull();

      vi.advanceTimersByTime(3500);
      fixture.detectChanges();

      expect(service.notification()).toBeNull();
      expect(fixture.nativeElement.querySelector('.header-operation-notice')).toBeNull();
    } finally {
      vi.useRealTimers();
    }
  });
});
