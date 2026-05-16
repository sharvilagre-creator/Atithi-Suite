import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CommunicationService } from '../../core/services/communication.service';
import { ProviderSettingsPageComponent } from './provider-settings-page.component';

describe('ProviderSettingsPageComponent', () => {
  it('renders provider tabs and saves secret references through the service', async () => {
    const service = {
      getLookups: vi.fn().mockReturnValue(of(lookups())),
      getNotificationProviders: vi.fn().mockReturnValue(of([{ channel: 'Email', providerName: 'SMTP', environment: 'Sandbox', isEnabled: true, status: 'Active', secretReference: 'kv/smtp' }] as any)),
      saveNotificationProvider: vi.fn().mockReturnValue(of({ channel: 'Email', providerName: 'SMTP', environment: 'Sandbox', isEnabled: true, status: 'Active', secretReference: 'kv/smtp' } as any)),
    };

    await TestBed.configureTestingModule({
      imports: [ProviderSettingsPageComponent],
      providers: [{ provide: CommunicationService, useValue: service as unknown as CommunicationService }],
    }).compileComponents();

    const fixture = TestBed.createComponent(ProviderSettingsPageComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Email Provider');
    expect(fixture.nativeElement.textContent).toContain('SMS Provider');
    expect(fixture.nativeElement.textContent).toContain('WhatsApp Provider');
    expect(fixture.nativeElement.textContent).toContain('Push Provider');

    fixture.componentInstance.draft.providerName = 'SMTP';
    fixture.componentInstance.draft.secretReference = 'kv/smtp';
    fixture.componentInstance.save();

    expect(service.saveNotificationProvider).toHaveBeenCalledWith(expect.objectContaining({ channel: 'Email', secretReference: 'kv/smtp' }));
  });
});

function lookups() {
  return { templateTypes: [], channels: ['Email', 'SMS', 'WhatsApp', 'Push', 'InApp'], statuses: ['Active'], exampleVariables: [], hotels: [{ id: 'hotel-1', code: 'H1', name: 'Atithi', status: 'Active' }] };
}
