import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { SourceChannelService } from './source-channel.service';

describe('SourceChannelService', () => {
  let service: SourceChannelService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(SourceChannelService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends booking source list query params', () => {
    service.listBookingSources({ page: 2, size: 50, search: 'web', sourceType: 'Website', status: 'Active' }).subscribe();

    const request = http.expectOne(req => req.url === '/api/v1/booking-sources');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('size')).toBe('50');
    expect(request.request.params.get('search')).toBe('web');
    expect(request.request.params.get('sourceType')).toBe('Website');
    expect(request.request.params.get('status')).toBe('Active');
    request.flush({ items: [], totalCount: 0, page: 2, size: 50, pageSize: 50 });
  });

  it('saves booking source payloads', () => {
    const payload = {
      bookingSourceCode: 'MOBILE_APP',
      bookingSourceName: 'Mobile App',
      sourceType: 'Mobile',
      commissionApplicable: false,
      defaultCommissionType: 'None',
      defaultCommissionValue: 0,
      externalSourceCode: 'MOBILE',
      displayOrder: 2,
      status: 'Active',
    };

    service.createBookingSource(payload).subscribe(result => expect(result.bookingSourceCode).toBe('MOBILE_APP'));

    const request = http.expectOne('/api/v1/booking-sources');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(payload);
    request.flush({ id: 1, ...payload });
  });

  it('sends travel agent list query params on hotel scoped endpoints', () => {
    service.listTravelAgents('hotel-1', { page: 3, size: 20, search: 'booking', agentType: 'OTA', status: 'Blocked' }).subscribe();

    const request = http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/travel-agents');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('page')).toBe('3');
    expect(request.request.params.get('size')).toBe('20');
    expect(request.request.params.get('search')).toBe('booking');
    expect(request.request.params.get('agentType')).toBe('OTA');
    expect(request.request.params.get('status')).toBe('Blocked');
    request.flush({ items: [], totalCount: 0, page: 3, size: 20, pageSize: 20 });
  });

  it('creates and updates travel agents on hotel scoped endpoints', () => {
    const payload = {
      agentCode: 'OTA-BOOKING',
      agentName: 'Booking.com',
      agentType: 'OTA',
      contactPersonName: 'Connectivity Desk',
      contactEmail: 'desk@example.com',
      contactPhone: '+91-80000-20000',
      commissionType: 'Percentage',
      commissionValue: 15,
      paymentTermsDays: 15,
      externalAgentCode: 'BOOKING',
      status: 'Active',
      remarks: 'Preferred OTA',
    };

    service.createTravelAgent('hotel-1', payload).subscribe();
    const create = http.expectOne('/api/v1/hotels/hotel-1/travel-agents');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(payload);
    create.flush({ id: 'agent-1', hotelId: 'hotel-1', hotelName: 'Test Hotel', ...payload });

    service.updateTravelAgent('hotel-1', 'agent-1', payload).subscribe();
    const update = http.expectOne('/api/v1/hotels/hotel-1/travel-agents/agent-1');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body).toEqual(payload);
    update.flush(null);
  });

  it('uses hotel scoped travel agent endpoints', () => {
    service.deleteTravelAgent('hotel-1', 'agent-1').subscribe();

    const request = http.expectOne('/api/v1/hotels/hotel-1/travel-agents/agent-1');
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
