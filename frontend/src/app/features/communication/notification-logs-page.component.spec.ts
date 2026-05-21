import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { NotificationLogsPageComponent } from './notification-logs-page.component';

describe('NotificationLogsPageComponent', () => {
  it('renders log channel tabs and resend action', async () => {
    const row = logRow();
    const service = {
      listNotificationLogs: vi.fn().mockReturnValue(of({ items: [row], totalCount: 1, page: 1, pageSize: 20 })),
      getNotificationLog: vi.fn().mockReturnValue(of({ ...row, body: 'Body' })),
      resendNotificationLog: vi.fn().mockReturnValue(of({ queueId: 'queue-1', queueStatus: 'Pending', message: 'Queued' })),
    };

    await TestBed.configureTestingModule({
      imports: [NotificationLogsPageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(NotificationLogsPageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('All Logs');
    expect(fixture.nativeElement.textContent).toContain('Email Logs');
    expect(fixture.nativeElement.textContent).toContain('WhatsApp Logs');
    expect(fixture.nativeElement.textContent).toContain('PAYMENT_RECEIVED');

    fixture.componentInstance.resend(row as any);
    expect(service.resendNotificationLog).toHaveBeenCalledWith('log-1');
  });
});

function logRow() {
  return {
    id: 'log-1',
    queueId: 'queue-1',
    eventCode: 'PAYMENT_RECEIVED',
    channel: 'Email',
    recipientType: 'Guest',
    recipientName: 'Asha',
    recipientAddress: 'guest@example.com',
    subject: 'Payment received',
    deliveryStatus: 'Failed',
    providerName: 'SMTP',
    providerMessageId: 'msg-1',
    errorMessage: 'Provider timeout',
    createdOnUtc: '2026-05-15T08:00:00Z',
  };
}
