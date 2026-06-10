import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { of, throwError } from 'rxjs';
import type { PushDevice } from '../../core/models/communication.model';
import { CommunicationService } from '../../core/services/communication.service';
import { PushNotificationService } from '../../core/services/push-notification.service';
import { TranslationService } from '../../core/services/translation.service';
import { PushDevicesPageComponent } from './push-devices-page.component';

describe('PushDevicesPageComponent', () => {
  let fixture: ComponentFixture<PushDevicesPageComponent>;
  let communication: ReturnType<typeof createCommunicationStub>;
  let push: {
    status: ReturnType<typeof signal<string>>;
    lastError: ReturnType<typeof signal<string | null>>;
    registerCurrentDevice: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    communication = createCommunicationStub();
    push = {
      status: signal('idle'),
      lastError: signal<string | null>(null),
      registerCurrentDevice: vi.fn(() => Promise.resolve(pushDevice({ id: 'device-new' }))),
    };

    await TestBed.configureTestingModule({
      imports: [PushDevicesPageComponent],
      providers: [
        { provide: CommunicationService, useValue: communication },
        { provide: PushNotificationService, useValue: push },
        { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string, params?: Record<string, string | number>) => render(fallback, params) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PushDevicesPageComponent);
    fixture.detectChanges();
  });

  it('loads device list and renders active count', () => {
    expect(communication.listPushDevices).toHaveBeenCalled();
    expect(fixture.componentInstance.rows).toHaveLength(2);
    expect(fixture.componentInstance.activeCount).toBe(1);
    expect((fixture.nativeElement.textContent as string)).toContain('Push Devices');
    expect((fixture.nativeElement.textContent as string)).toContain('Chrome on Windows');
  });

  it('selects a device, sends a push test, and reports delivery status', () => {
    const component = fixture.componentInstance;
    component.selectForTest(component.rows[0]);
    component.testTitle = ' Manager alert ';
    component.testMessage = ' Ready now ';

    component.sendTest();

    expect(component.testDeviceId).toBe('device-1');
    expect(communication.sendPushTest).toHaveBeenCalledWith({
      deviceId: 'device-1',
      title: 'Manager alert',
      message: 'Ready now',
    });
    expect(component.statusText).toContain('Sent');
    expect(component.isError).toBe(false);
  });

  it('unregisters devices and refreshes the list', () => {
    communication.listPushDevices.mockClear();

    fixture.componentInstance.unregister(fixture.componentInstance.rows[0]);

    expect(communication.unregisterPushDevice).toHaveBeenCalledWith({ deviceId: 'device-1' });
    expect(communication.listPushDevices).toHaveBeenCalled();
    expect(fixture.componentInstance.statusText).toBe('Device unregistered.');
  });

  it('registers current browser and reloads devices', async () => {
    communication.listPushDevices.mockClear();

    await fixture.componentInstance.registerDevice();

    expect(push.registerCurrentDevice).toHaveBeenCalled();
    expect(fixture.componentInstance.statusText).toBe('Browser registered for push notifications.');
    expect(communication.listPushDevices).toHaveBeenCalled();
  });

  it('shows registration and load errors', async () => {
    push.registerCurrentDevice.mockResolvedValueOnce(null);
    push.lastError.set('Push denied');

    await fixture.componentInstance.registerDevice();

    expect(fixture.componentInstance.isError).toBe(true);
    expect(fixture.componentInstance.statusText).toBe('Push denied');
  });

  it('shows error state when device list cannot load', async () => {
    TestBed.resetTestingModule();
    const failingCommunication = createCommunicationStub();
    failingCommunication.listPushDevices.mockReturnValue(throwError(() => new Error('network')));

    await TestBed.configureTestingModule({
      imports: [PushDevicesPageComponent],
      providers: [
        { provide: CommunicationService, useValue: failingCommunication },
        { provide: PushNotificationService, useValue: push },
        { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string) => fallback } },
      ],
    }).compileComponents();

    const errorFixture = TestBed.createComponent(PushDevicesPageComponent);
    errorFixture.detectChanges();

    expect(errorFixture.componentInstance.loading).toBe(false);
    expect(errorFixture.componentInstance.error).toContain('Push devices could not be loaded');
  });
});

function createCommunicationStub() {
  return {
    listPushDevices: vi.fn(() => of({ items: [pushDevice(), pushDevice({ id: 'device-2', deviceName: 'Firefox on Linux', isActive: false })], totalCount: 2 })),
    sendPushTest: vi.fn(() => of({ deliveryStatus: 'Sent', message: 'Push test sent.' })),
    unregisterPushDevice: vi.fn(() => of(null)),
  };
}

function pushDevice(overrides: Partial<PushDevice> = {}): PushDevice {
  return {
    id: 'device-1',
    deviceTokenHash: 'hash-1',
    platform: 'Web',
    pushProvider: 'FCM',
    deviceName: 'Chrome on Windows',
    browserName: 'Chrome',
    appVersion: 'web',
    osVersion: 'Windows',
    isActive: true,
    lastSeenOnUtc: '2026-06-10T09:30:00Z',
    createdOnUtc: '2026-06-10T09:00:00Z',
    ...overrides,
  };
}

function render(value: string, params?: Record<string, string | number>) {
  return Object.entries(params ?? {}).reduce((text, [key, param]) => text.replace(`{${key}}`, String(param)), value);
}
