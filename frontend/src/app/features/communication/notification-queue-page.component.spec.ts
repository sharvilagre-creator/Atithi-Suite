import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { NotificationQueuePageComponent } from './notification-queue-page.component';

describe('NotificationQueuePageComponent', () => {
  it('renders queue tabs, rows, and action buttons', async () => {
    const row = queueRow();
    const service = {
      listNotificationQueue: vi.fn().mockReturnValue(of({ items: [row], totalCount: 1, page: 1, pageSize: 20 })),
      getNotificationQueueItem: vi.fn().mockReturnValue(of({ ...row, body: 'Body', attachments: [] })),
      retryNotificationQueueItem: vi.fn().mockReturnValue(of({ queueId: row.id, queueStatus: 'Pending', message: 'Retry queued' })),
      cancelNotificationQueueItem: vi.fn().mockReturnValue(of({ queueId: row.id, queueStatus: 'Cancelled', message: 'Cancelled' })),
      markNotificationQueueItemSkipped: vi.fn().mockReturnValue(of({ queueId: row.id, queueStatus: 'Skipped', message: 'Skipped' })),
    };

    await TestBed.configureTestingModule({
      imports: [NotificationQueuePageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(NotificationQueuePageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Pending');
    expect(fixture.nativeElement.textContent).toContain('Failed');
    expect(fixture.nativeElement.textContent).toContain('Retry');
    expect(fixture.nativeElement.textContent).toContain('BOOKING_CONFIRMED');

    fixture.componentInstance.retry(row as any);
    expect(service.retryNotificationQueueItem).toHaveBeenCalledWith('queue-1');
  });
});

function queueRow() {
  return {
    id: 'queue-1',
    eventCode: 'BOOKING_CONFIRMED',
    channel: 'Email',
    recipientType: 'Guest',
    recipientName: 'Raj',
    recipientAddress: 'guest@example.com',
    subject: 'Booking confirmed',
    priority: 'Normal',
    queueStatus: 'Failed',
    scheduledOnUtc: '2026-05-15T08:00:00Z',
    attemptCount: 1,
    maxAttempts: 3,
    lastError: 'Provider timeout',
    createdOnUtc: '2026-05-15T08:00:00Z',
  };
}
