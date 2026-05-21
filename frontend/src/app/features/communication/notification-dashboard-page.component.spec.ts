import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { NotificationDashboardPageComponent } from './notification-dashboard-page.component';

describe('NotificationDashboardPageComponent', () => {
  it('renders notification health metrics', async () => {
    const service = {
      getNotificationDashboard: vi.fn().mockReturnValue(of({
        pendingCount: 4,
        failedCount: 1,
        sentTodayCount: 12,
        skippedTodayCount: 2,
        unreadInAppCount: 3,
        activeTemplateCount: 8,
        activeRuleCount: 5,
        enabledReminderCount: 6,
      })),
    };

    await TestBed.configureTestingModule({
      imports: [NotificationDashboardPageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(NotificationDashboardPageComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Failed');
    expect(text).toContain('Pending');
    expect(text).toContain('Sent Today');
    expect(text).toContain('Unread In-app');
    expect(text).toContain('Needs review');
  });
});
