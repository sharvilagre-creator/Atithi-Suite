import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { InAppNotificationsPageComponent } from './in-app-notifications-page.component';

describe('InAppNotificationsPageComponent', () => {
  it('renders inbox, staff, and broadcast tabs with unread notifications', async () => {
    const row = { id: 'inapp-1', userId: 'user-1', eventCode: 'BROADCAST_MESSAGE', title: 'Front desk update', message: 'Shift briefing', priority: 'Normal', isRead: false, createdOnUtc: '2026-05-15T08:00:00Z' };
    const service = {
      getLookups: vi.fn().mockReturnValue(of(lookups())),
      listInAppNotifications: vi.fn().mockReturnValue(of({ items: [row], totalCount: 1, page: 1, pageSize: 50 })),
      createInAppNotification: vi.fn().mockReturnValue(of(row as any)),
      markInAppNotificationRead: vi.fn().mockReturnValue(of({ ...row, isRead: true } as any)),
    };

    await TestBed.configureTestingModule({
      imports: [InAppNotificationsPageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(InAppNotificationsPageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Inbox');
    expect(fixture.nativeElement.textContent).toContain('Staff Notifications');
    expect(fixture.nativeElement.textContent).toContain('Broadcast Message');
    expect(fixture.nativeElement.textContent).toContain('Front desk update');

    fixture.componentInstance.markRead(row as any);
    expect(service.markInAppNotificationRead).toHaveBeenCalledWith('inapp-1');
  });
});

function lookups() {
  return { templateTypes: [], channels: [], statuses: [], exampleVariables: [], hotels: [{ id: 'hotel-1', code: 'H1', name: 'Atithi', status: 'Active' }] };
}
