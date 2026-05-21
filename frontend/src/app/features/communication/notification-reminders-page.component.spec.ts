import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { NotificationRemindersPageComponent } from './notification-reminders-page.component';

describe('NotificationRemindersPageComponent', () => {
  it('renders reminder tabs and saves default schedules', async () => {
    const service = {
      getLookups: vi.fn().mockReturnValue(of(lookups())),
      listReminderSchedules: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, page: 1, pageSize: 50 })),
      listManagerSummarySchedules: vi.fn().mockReturnValue(of({ items: [], totalCount: 0 })),
      saveReminderSchedule: vi.fn().mockReturnValue(of({ id: 'reminder-1', hotelId: 'hotel-1', reminderCode: 'CHECKIN_REMINDER', reminderName: 'Check-in Reminders', eventCode: 'CHECKIN_REMINDER', channel: 'Email', recipientType: 'Guest', triggerType: 'BeforeCheckIn', offsetMinutes: 1440, isEnabled: true, status: 'Active' } as any)),
      saveManagerSummarySchedule: vi.fn().mockReturnValue(of({ id: 'summary-1', hotelId: 'hotel-1', scheduleName: 'Daily Manager Summary', sendTimeLocal: '08:00:00', summaryPeriod: 'PreviousDay', channel: 'Email', isEnabled: true, status: 'Active' } as any)),
    };

    await TestBed.configureTestingModule({
      imports: [NotificationRemindersPageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(NotificationRemindersPageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Check-in Reminders');
    expect(fixture.nativeElement.textContent).toContain('Checkout Reminders');
    expect(fixture.nativeElement.textContent).toContain('Daily Manager Summary');

    fixture.componentInstance.saveDefault();
    expect(service.saveReminderSchedule).toHaveBeenCalledWith(expect.objectContaining({ reminderCode: 'CHECKIN_REMINDER', channel: 'Email' }));
  });
});

function lookups() {
  return { templateTypes: [], channels: ['Email'], statuses: ['Active'], exampleVariables: [], hotels: [{ id: 'hotel-1', code: 'H1', name: 'Atithi', status: 'Active' }] };
}
