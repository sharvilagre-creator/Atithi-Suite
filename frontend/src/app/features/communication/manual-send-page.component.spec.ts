import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { ManualSendPageComponent } from './manual-send-page.component';

describe('ManualSendPageComponent', () => {
  it('renders send tabs and queues manual notifications', async () => {
    const service = {
      getLookups: vi.fn().mockReturnValue(of(lookups())),
      listNotificationTemplates: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, page: 1, size: 100, pageSize: 100 } as any)),
      sendManualNotification: vi.fn().mockReturnValue(of({ queueId: 'queue-1', queueStatus: 'Pending', message: 'Manual notification queued.' })),
    };

    await TestBed.configureTestingModule({
      imports: [ManualSendPageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(ManualSendPageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Send Email');
    expect(fixture.nativeElement.textContent).toContain('Send SMS');
    expect(fixture.nativeElement.textContent).toContain('Send WhatsApp');
    expect(fixture.nativeElement.textContent).toContain('Send In-app Notification');

    fixture.componentInstance.draft.recipientAddress = 'guest@example.com';
    fixture.componentInstance.draft.subject = 'Hello';
    fixture.componentInstance.draft.message = 'Welcome';
    fixture.componentInstance.send();

    expect(service.sendManualNotification).toHaveBeenCalledWith(expect.objectContaining({ recipientAddress: 'guest@example.com' }));
  });
});

function lookups() {
  return { templateTypes: [], channels: ['Email'], statuses: ['Active'], exampleVariables: [], hotels: [{ id: 'hotel-1', code: 'H1', name: 'Atithi', status: 'Active' }] };
}
