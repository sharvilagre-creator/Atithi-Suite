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
});
