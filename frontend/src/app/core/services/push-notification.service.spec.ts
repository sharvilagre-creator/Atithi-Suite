import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import type { PushDevice } from '../models/communication.model';
import { CommunicationService } from './communication.service';
import { PUSH_MESSAGING_GATEWAY, type PushMessagingGateway, PushNotificationService } from './push-notification.service';

describe('PushNotificationService', () => {
  let communication: { registerPushDevice: ReturnType<typeof vi.fn> };
  let authUser: ReturnType<typeof signal<{ selectedHotelId?: string } | null>>;
  let foregroundHandler: ((payload: unknown) => void) | null;
  let gateway: {
    messagingEnabled: ReturnType<typeof vi.fn>;
    isSupported: ReturnType<typeof vi.fn>;
    registerServiceWorker: ReturnType<typeof vi.fn>;
    getDeviceToken: ReturnType<typeof vi.fn>;
    onForegroundMessage: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    foregroundHandler = null;
    installBrowserPushGlobals({ permission: 'granted' });
    communication = { registerPushDevice: vi.fn(() => of(pushDevice())) };
    authUser = signal<{ selectedHotelId?: string } | null>({ selectedHotelId: 'hotel-1' });
    gateway = {
      messagingEnabled: vi.fn(() => true),
      isSupported: vi.fn(() => Promise.resolve(true)),
      registerServiceWorker: vi.fn(() => Promise.resolve({ scope: '/' })),
      getDeviceToken: vi.fn(() => Promise.resolve('fcm-token')),
      onForegroundMessage: vi.fn((handler: (payload: unknown) => void) => {
        foregroundHandler = handler;
        return Promise.resolve(vi.fn());
      }),
    };
  });

  it('sets unsupported status when Firebase messaging is not supported', async () => {
    gateway.isSupported.mockResolvedValue(false);
    const service = createService();

    const device = await service.registerCurrentDevice();

    expect(device).toBeNull();
    expect(service.status()).toBe('unsupported');
    expect(service.permission()).toBe('unsupported');
    expect(communication.registerPushDevice).not.toHaveBeenCalled();
  });

  it('returns permission-denied when the browser denies notification permission', async () => {
    installBrowserPushGlobals({ permission: 'default', requestResult: 'denied' });
    const service = createService();

    const device = await service.registerCurrentDevice();

    expect(device).toBeNull();
    expect(service.status()).toBe('permission-denied');
    expect(service.permission()).toBe('denied');
    expect(gateway.getDeviceToken).not.toHaveBeenCalled();
    expect(communication.registerPushDevice).not.toHaveBeenCalled();
  });

  it('registers the FCM token with device metadata and listens for foreground messages', async () => {
    const messages: unknown[] = [];
    const service = createService();
    service.foregroundMessage$.subscribe(message => messages.push(message));

    const device = await service.registerCurrentDevice();
    foregroundHandler?.({ data: { eventCode: 'ROOM_READY' } });

    expect(device?.id).toBe('device-1');
    expect(service.status()).toBe('registered');
    expect(gateway.registerServiceWorker).toHaveBeenCalled();
    expect(gateway.getDeviceToken).toHaveBeenCalledWith(expect.any(Object));
    expect(communication.registerPushDevice).toHaveBeenCalledWith(expect.objectContaining({
      deviceToken: 'fcm-token',
      platform: 'Web',
      pushProvider: 'FCM',
      hotelId: 'hotel-1',
      appVersion: 'web',
    }));
    expect(messages).toEqual([{ data: { eventCode: 'ROOM_READY' } }]);
  });

  it('reports registration failures without throwing', async () => {
    communication.registerPushDevice.mockReturnValueOnce(throwError(() => new Error('API rejected token')));
    const service = createService();

    const device = await service.registerCurrentDevice();

    expect(device).toBeNull();
    expect(service.status()).toBe('failed');
    expect(service.lastError()).toBe('API rejected token');
  });

  it('reports missing Firebase public config before browser permission checks', async () => {
    gateway.messagingEnabled.mockReturnValue(false);
    installBrowserPushGlobals({ permission: 'default', requestResult: 'denied' });
    const service = createService();

    const device = await service.registerCurrentDevice();

    expect(device).toBeNull();
    expect(service.status()).toBe('config-missing');
    expect(Notification.requestPermission).not.toHaveBeenCalled();
  });

  function createService() {
    TestBed.configureTestingModule({
      providers: [
        PushNotificationService,
        { provide: CommunicationService, useValue: communication },
        { provide: AuthService, useValue: { currentUser: authUser } },
        { provide: PUSH_MESSAGING_GATEWAY, useValue: gateway as unknown as PushMessagingGateway },
      ],
    });
    return TestBed.inject(PushNotificationService);
  }
});

function installBrowserPushGlobals(options: { permission: NotificationPermission; requestResult?: NotificationPermission }) {
  const notification = {
    permission: options.permission,
    requestPermission: vi.fn(() => Promise.resolve(options.requestResult ?? options.permission)),
  };
  Object.defineProperty(window, 'Notification', {
    configurable: true,
    value: notification,
  });
  Object.defineProperty(navigator, 'serviceWorker', {
    configurable: true,
    value: {
      register: vi.fn(() => Promise.resolve({ scope: '/' })),
    },
  });
  Object.defineProperty(navigator, 'userAgent', {
    configurable: true,
    value: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/125.0 Safari/537.36',
  });
}

function pushDevice(overrides: Partial<PushDevice> = {}): PushDevice {
  return {
    id: 'device-1',
    deviceTokenHash: 'hash',
    platform: 'Web',
    pushProvider: 'FCM',
    deviceName: 'Chrome on Windows',
    browserName: 'Chrome',
    appVersion: 'web',
    osVersion: 'Windows',
    isActive: true,
    createdOnUtc: '2026-06-10T09:00:00Z',
    ...overrides,
  };
}
