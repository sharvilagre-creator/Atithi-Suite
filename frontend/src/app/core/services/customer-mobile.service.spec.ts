import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CustomerMobileService } from './customer-mobile.service';

describe('CustomerMobileService', () => {
  let service: CustomerMobileService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(CustomerMobileService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads app config with mobile headers', () => {
    service.appConfig({ appVersion: '1.0.0', platform: 'Android', deviceId: 'device-1' })
      .subscribe(config => expect(config.minimumAppVersion).toBe('1.0.0'));

    const request = http.expectOne('/api/v1/mobile/app-config');
    expect(request.request.method).toBe('GET');
    expect(request.request.headers.get('X-App-Version')).toBe('1.0.0');
    expect(request.request.headers.get('X-Platform')).toBe('Android');
    expect(request.request.headers.get('X-Device-Id')).toBe('device-1');
    request.flush({ success: true, message: '', messageCode: 'OK', data: { minimumAppVersion: '1.0.0', supportedLanguages: ['en-IN'], defaultLanguage: 'en-IN', defaultCurrency: 'INR', features: {}, maintenanceMode: false } });
  });

  it('registers and unregisters devices with trimmed payloads', () => {
    service.registerDevice({
      deviceToken: ' token ',
      platform: ' Android ',
      deviceId: ' device-1 ',
      pushProvider: ' FCM ',
      appVersion: ' 1.0.0 ',
    }, { platform: 'Android' }).subscribe(response => expect(response.deviceRegistrationId).toBe('device-reg-1'));

    const register = http.expectOne('/api/v1/mobile/devices/register');
    expect(register.request.method).toBe('POST');
    expect(register.request.headers.get('X-Platform')).toBe('Android');
    expect(register.request.body.deviceToken).toBe('token');
    expect(register.request.body.platform).toBe('Android');
    expect(register.request.body.deviceId).toBe('device-1');
    register.flush({ success: true, message: '', messageCode: 'OK', data: { deviceRegistrationId: 'device-reg-1', deviceToken: 'token', platform: 'Android', isActive: true, lastSeenOnUtc: '2026-05-30T10:00:00Z' } });

    service.unregisterDevice({ deviceToken: ' token ' }, { deviceId: 'device-1' }).subscribe();
    const unregister = http.expectOne('/api/v1/mobile/devices/unregister');
    expect(unregister.request.method).toBe('POST');
    expect(unregister.request.headers.get('X-Device-Id')).toBe('device-1');
    expect(unregister.request.body.deviceToken).toBe('token');
    unregister.flush(null);
  });

  it('lists notifications with pagination and marks read', () => {
    service.notifications({ unreadOnly: true, page: 2, pageSize: 5 }, { platform: 'iOS' })
      .subscribe(page => expect(page.items[0].notificationId).toBe('notification-1'));

    const list = http.expectOne(req =>
      req.url === '/api/v1/mobile/notifications' &&
      req.params.get('unreadOnly') === 'true' &&
      req.params.get('page') === '2' &&
      req.params.get('pageSize') === '5'
    );
    expect(list.request.headers.get('X-Platform')).toBe('iOS');
    list.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        items: [{ notificationId: 'notification-1', eventCode: 'BookingConfirmed', title: 'Booking confirmed', body: 'Done', channel: 'InApp', isRead: false, createdOnUtc: '2026-05-30T10:00:00Z' }],
        totalCount: 1,
        page: 2,
        pageSize: 5,
      },
    });

    service.markNotificationRead('notification-1').subscribe(response => expect(response.isRead).toBe(true));
    const read = http.expectOne('/api/v1/mobile/notifications/notification-1/read');
    expect(read.request.method).toBe('POST');
    read.flush({ success: true, message: '', messageCode: 'OK', data: { notificationId: 'notification-1', isRead: true, readOnUtc: '2026-05-30T10:05:00Z' } });
  });
});
