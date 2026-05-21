import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { NotificationRulesPageComponent } from './notification-rules-page.component';

describe('NotificationRulesPageComponent', () => {
  it('renders rule tabs and saves backend-owned rules', async () => {
    const service = {
      getLookups: vi.fn().mockReturnValue(of(lookups())),
      listNotificationRules: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, page: 1, pageSize: 100 })),
      saveNotificationRule: vi.fn().mockReturnValue(of({ id: 'rule-1', hotelId: 'hotel-1', eventCode: 'BOOKING_CONFIRMED', channel: 'SMS', recipientType: 'Guest', isEnabled: false, sendImmediately: true, delayMinutes: 0, status: 'Active' } as any)),
    };

    await TestBed.configureTestingModule({
      imports: [NotificationRulesPageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(NotificationRulesPageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Event Rules');
    expect(fixture.nativeElement.textContent).toContain('Channel Rules');
    expect(fixture.nativeElement.textContent).toContain('Recipient Rules');
    expect(fixture.nativeElement.textContent).toContain('Housekeeping Alert Rules');
    expect(fixture.nativeElement.textContent).toContain('Maintenance Alert Rules');

    fixture.componentInstance.draft.eventCode = 'BOOKING_CONFIRMED';
    fixture.componentInstance.draft.channel = 'SMS';
    fixture.componentInstance.draft.isEnabled = false;
    fixture.componentInstance.save();

    expect(service.saveNotificationRule).toHaveBeenCalledWith(expect.objectContaining({ eventCode: 'BOOKING_CONFIRMED', channel: 'SMS', isEnabled: false }));
  });
});

function lookups() {
  return { templateTypes: [], channels: ['Email', 'SMS'], statuses: ['Active'], exampleVariables: [], hotels: [{ id: 'hotel-1', code: 'H1', name: 'Atithi', status: 'Active' }] };
}
