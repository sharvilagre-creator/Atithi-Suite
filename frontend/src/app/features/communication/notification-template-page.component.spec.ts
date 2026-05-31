import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { TranslationService } from '../../core/services/translation.service';
import { NotificationTemplatePageComponent } from './notification-template-page.component';

class FakeTranslationService {
  private readonly labels: Record<string, string> = {
    'communication.channel.inApp': 'In-app',
    'localization.language.mr-IN': 'Marathi',
  };

  translate(key: string, params?: Record<string, string | number>) {
    return this.interpolate(this.labels[key] ?? key, params);
  }

  translateOrDefault(key: string | undefined, fallback: string, params?: Record<string, string | number>) {
    return this.interpolate(key ? this.labels[key] ?? fallback : fallback, params);
  }

  private interpolate(value: string, params?: Record<string, string | number>) {
    return Object.entries(params ?? {}).reduce(
      (message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)),
      value
    );
  }
}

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
      providers: [
        { provide: CommunicationService, useValue: service as unknown as CommunicationService },
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(NotificationTemplatePageComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Email');
    expect(text).toContain('SMS');
    expect(text).toContain('WhatsApp');
    expect(text).toContain('In-app');
    expect(text).toContain('Marathi');
    expect(text).toContain('Template Library');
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
    languageCode: 'mr-IN',
    isDefault: true,
    status: 'Active',
  };
}

function lookups() {
  return { templateTypes: ['BookingConfirmation'], channels: ['Email', 'SMS', 'WhatsApp', 'InApp'], statuses: ['Active', 'Inactive'], exampleVariables: ['GuestName'], hotels: [] };
}
