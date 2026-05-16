import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { NotificationTemplatePageComponent } from './notification-template-page.component';

describe('NotificationTemplatePageComponent', () => {
  it('shows channel tabs and loads template rows', async () => {
    const service = {
      getLookups: vi.fn().mockReturnValue(of(lookups())),
      listNotificationTemplates: vi.fn().mockReturnValue(of({ items: [template()], totalCount: 1, page: 1, size: 20, pageSize: 20 } as any)),
      createNotificationTemplate: vi.fn().mockReturnValue(of(template() as any)),
      updateNotificationTemplate: vi.fn().mockReturnValue(of(template() as any)),
      deleteNotificationTemplate: vi.fn().mockReturnValue(of(undefined as any)),
      previewNotificationTemplate: vi.fn().mockReturnValue(of({ subject: 'Hello Raj', body: 'Body', missingVariables: [], warnings: [] })),
      testSendNotificationTemplate: vi.fn().mockReturnValue(of({ queueId: 'queue-1', queueStatus: 'Pending', message: 'Queued' })),
    };

    await TestBed.configureTestingModule({
      imports: [NotificationTemplatePageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(NotificationTemplatePageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Email Templates');
    expect(fixture.nativeElement.textContent).toContain('SMS Templates');
    expect(fixture.nativeElement.textContent).toContain('WhatsApp Templates');
    expect(fixture.nativeElement.textContent).toContain('In-app Templates');
    expect(service.listNotificationTemplates).toHaveBeenCalled();
  });
});

function template() {
  return {
    id: 'template-1',
    templateCode: 'BOOKING_CONFIRMED',
    templateName: 'Booking Confirmation',
    templateType: 'BookingConfirmation',
    channel: 'Email',
    subject: 'Booking {{BookingNumber}}',
    subjectTemplate: 'Booking {{BookingNumber}}',
    body: 'Dear {{GuestName}}',
    bodyTemplate: 'Dear {{GuestName}}',
    availableVariables: ['GuestName'],
    languageCode: 'en',
    isDefault: true,
    status: 'Active',
  };
}

function lookups() {
  return { templateTypes: ['BookingConfirmation'], channels: ['Email', 'SMS', 'WhatsApp', 'InApp'], statuses: ['Active', 'Inactive'], exampleVariables: ['GuestName'], hotels: [] };
}
