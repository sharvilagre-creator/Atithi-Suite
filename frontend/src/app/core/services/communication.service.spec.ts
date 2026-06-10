import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CommunicationService } from './communication.service';

describe('CommunicationService notification endpoints', () => {
  let service: CommunicationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CommunicationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads provider settings with channel filters', () => {
    service.getNotificationProviders('hotel-1', ' Email ').subscribe(response => expect(response).toEqual([]));

    const request = http.expectOne(req =>
      req.url === '/api/v1/notifications/providers' &&
      req.params.get('hotelId') === 'hotel-1' &&
      req.params.get('channel') === 'Email'
    );
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('posts manual notifications through the audited send endpoint', () => {
    service
      .sendManualNotification({
        hotelId: 'hotel-1',
        channel: 'Email',
        recipientType: 'Guest',
        recipientAddress: 'guest@example.com',
        subject: 'Hello',
        message: 'Welcome',
        variables: {},
      })
      .subscribe(response => expect(response.queueStatus).toBe('Pending'));

    const request = http.expectOne('/api/v1/notifications/manual-send');
    expect(request.request.method).toBe('POST');
    expect(request.request.body.recipientAddress).toBe('guest@example.com');
    request.flush({ queueId: 'queue-1', queueStatus: 'Pending', message: 'Queued' });
  });

  it('uses queue, log, in-app, reminder, and rule routes', () => {
    service.listNotificationQueue({ page: 1, pageSize: 20, queueStatus: 'Failed' }).subscribe();
    service.listNotificationLogs({ page: 1, pageSize: 20, channel: 'WhatsApp' }).subscribe();
    service.listInAppNotifications({ page: 1, pageSize: 50, isRead: false }).subscribe();
    service.listReminderSchedules({ page: 1, pageSize: 50, reminderCode: 'CHECKIN_REMINDER' }).subscribe();
    service.listNotificationRules({ page: 1, pageSize: 50, channel: 'SMS' }).subscribe();

    expect(http.expectOne(req => req.url === '/api/v1/notifications/queue' && req.params.get('queueStatus') === 'Failed').request.method).toBe('GET');
    expect(http.expectOne(req => req.url === '/api/v1/notifications/logs' && req.params.get('channel') === 'WhatsApp').request.method).toBe('GET');
    expect(http.expectOne(req => req.url === '/api/v1/notifications/in-app' && req.params.get('isRead') === 'false').request.method).toBe('GET');
    expect(http.expectOne(req => req.url === '/api/v1/notifications/reminder-schedules' && req.params.get('reminderCode') === 'CHECKIN_REMINDER').request.method).toBe('GET');
    expect(http.expectOne(req => req.url === '/api/v1/notifications/rules' && req.params.get('channel') === 'SMS').request.method).toBe('GET');

    http.match(() => true).forEach(req => req.flush({ items: [], totalCount: 0, page: 1, pageSize: 20, size: 20 }));
  });

  it('uses unread, detail, read-all, unread, and archive in-app endpoints', () => {
    service.getUnreadNotificationCount(' hotel-1 ').subscribe(response => expect(response.unreadCount).toBe(2));
    service.getInAppNotification('notification-1').subscribe(response => expect(response.id).toBe('notification-1'));
    service.markInAppNotificationRead('notification-1').subscribe(response => expect(response.isRead).toBe(true));
    service.markInAppNotificationUnread('notification-1').subscribe(response => expect(response.isRead).toBe(false));
    service.markAllInAppNotificationsRead({ eventCode: 'PAYMENT_FAILED' }).subscribe(response => expect(response.updatedCount).toBe(4));
    service.archiveInAppNotification('notification-1').subscribe(response => expect(response.isArchived).toBe(true));
    service.archiveAllInAppNotifications({ eventCode: 'ROOM_READY' }).subscribe(response => expect(response.unreadCount).toBe(0));

    const unread = http.expectOne(req => req.url === '/api/v1/notifications/unread-count' && req.params.get('hotelId') === 'hotel-1');
    expect(unread.request.method).toBe('GET');
    unread.flush({ unreadCount: 2 });

    const detail = http.expectOne('/api/v1/notifications/in-app/notification-1');
    expect(detail.request.method).toBe('GET');
    detail.flush(inApp({ id: 'notification-1' }));

    const read = http.expectOne('/api/v1/notifications/in-app/notification-1/mark-read');
    expect(read.request.method).toBe('POST');
    read.flush(inApp({ id: 'notification-1', isRead: true }));

    const unreadPost = http.expectOne('/api/v1/notifications/in-app/notification-1/mark-unread');
    expect(unreadPost.request.method).toBe('POST');
    unreadPost.flush(inApp({ id: 'notification-1', isRead: false }));

    const readAll = http.expectOne('/api/v1/notifications/in-app/read-all');
    expect(readAll.request.method).toBe('POST');
    expect(readAll.request.body).toEqual({ eventCode: 'PAYMENT_FAILED' });
    readAll.flush({ updatedCount: 4, unreadCount: 0 });

    const archive = http.expectOne('/api/v1/notifications/in-app/notification-1/archive');
    expect(archive.request.method).toBe('POST');
    archive.flush(inApp({ id: 'notification-1', isArchived: true }));

    const archiveAll = http.expectOne('/api/v1/notifications/in-app/archive-all');
    expect(archiveAll.request.method).toBe('POST');
    expect(archiveAll.request.body).toEqual({ eventCode: 'ROOM_READY' });
    archiveAll.flush({ updatedCount: 1, unreadCount: 0 });
  });

  it('uses push device, push test, and notification preference endpoints', () => {
    service.listPushDevices().subscribe(response => expect(response.totalCount).toBe(1));
    service.registerPushDevice({ deviceToken: 'token', platform: 'Web', pushProvider: 'FCM', hotelId: 'hotel-1' }).subscribe(response => expect(response.deviceTokenHash).toBe('hash'));
    service.unregisterPushDevice({ deviceId: 'device-1' }).subscribe(() => expect(true).toBe(true));
    service.sendPushTest({ deviceId: 'device-1', title: 'Test', message: 'Hello' }).subscribe(response => expect(response.deliveryStatus).toBe('Sent'));
    service.listNotificationPreferences(' PAYMENT_FAILED ').subscribe(response => expect(response.items[0].eventCode).toBe('PAYMENT_FAILED'));
    service.saveNotificationPreference({
      eventCode: 'PAYMENT_FAILED',
      allowInApp: true,
      allowPush: false,
      allowEmail: true,
      allowSms: true,
      allowWhatsApp: true,
      isMuted: false,
      preferredLanguageCode: 'en-IN',
    }).subscribe(response => expect(response.allowPush).toBe(false));

    const devices = http.expectOne('/api/v1/push/devices');
    expect(devices.request.method).toBe('GET');
    devices.flush({ items: [pushDevice()], totalCount: 1 });

    const register = http.expectOne('/api/v1/push/devices/register');
    expect(register.request.method).toBe('POST');
    expect(register.request.body.deviceToken).toBe('token');
    register.flush(pushDevice({ deviceTokenHash: 'hash' }));

    const unregister = http.expectOne('/api/v1/push/devices/unregister');
    expect(unregister.request.method).toBe('POST');
    expect(unregister.request.body).toEqual({ deviceId: 'device-1' });
    unregister.flush(null);

    const test = http.expectOne('/api/v1/push/test');
    expect(test.request.method).toBe('POST');
    expect(test.request.body.title).toBe('Test');
    test.flush({ deliveryStatus: 'Sent', message: 'Push test sent.' });

    const preferences = http.expectOne(req => req.url === '/api/v1/notifications/preferences' && req.params.get('eventCode') === 'PAYMENT_FAILED');
    expect(preferences.request.method).toBe('GET');
    preferences.flush({ items: [{ id: 'pref-1', eventCode: 'PAYMENT_FAILED', allowPush: true }], totalCount: 1 });

    const savePreference = http.expectOne('/api/v1/notifications/preferences');
    expect(savePreference.request.method).toBe('PUT');
    expect(savePreference.request.body.allowPush).toBe(false);
    savePreference.flush({ id: 'pref-1', eventCode: 'PAYMENT_FAILED', allowPush: false });
  });
});

function inApp(overrides: Record<string, unknown> = {}) {
  return {
    id: 'notification-1',
    eventCode: 'ROOM_READY',
    title: 'Room ready',
    message: 'Room 101 is ready.',
    priority: 'Normal',
    createdOnUtc: '2026-06-10T09:00:00Z',
    isRead: false,
    isArchived: false,
    ...overrides,
  };
}

function pushDevice(overrides: Record<string, unknown> = {}) {
  return {
    id: 'device-1',
    deviceTokenHash: 'hash',
    platform: 'Web',
    pushProvider: 'FCM',
    isActive: true,
    createdOnUtc: '2026-06-10T09:00:00Z',
    ...overrides,
  };
}
