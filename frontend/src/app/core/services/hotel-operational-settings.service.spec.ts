import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { HotelOperationalSettingsService } from './hotel-operational-settings.service';

describe('HotelOperationalSettingsService', () => {
  let service: HotelOperationalSettingsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [HotelOperationalSettingsService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(HotelOperationalSettingsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('sends list query params', () => {
    service
      .listSettings({ page: 2, size: 8, search: 'grand', status: 'Active', sort: 'hotelName:asc' })
      .subscribe(result => {
        expect(result.totalCount).toBe(1);
        expect(result.items[0].hotelName).toBe('Atithi Grand');
      });

    const req = http.expectOne(
      '/api/v1/property/hotel-operational-settings?page=2&size=8&search=grand&status=Active&sort=hotelName:asc'
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [{ id: 'setting-1', hotelId: 'hotel-1', hotelName: 'Atithi Grand', hotelCode: 'HTL001' }],
      totalCount: 1,
      page: 2,
      pageSize: 8,
    });
  });

  it('creates operational settings with normalized time and nullable optional numbers', () => {
    const payload = {
      hotelId: 'hotel-1',
      defaultCheckInTime: '14:00:00',
      defaultCheckoutTime: '11:00:00',
      earlyCheckInAllowed: false,
      lateCheckoutAllowed: false,
      minimumBookingNights: 1,
      maximumBookingNights: undefined,
      advanceBookingDays: undefined,
      sameDayBookingAllowed: true,
      autoRoomAssignment: true,
      overbookingAllowed: false,
      housekeepingRequiredBeforeCheckIn: true,
      defaultRoomStatusOnCheckout: 'Dirty',
      status: 'Active' as const,
    };

    service.createSetting(payload).subscribe(result => {
      expect(result.id).toBe('setting-1');
    });

    const req = http.expectOne('/api/v1/property/hotel-operational-settings');
    expect(req.request.method).toBe('POST');
    expect(req.request.body.defaultCheckInTime).toBe('14:00');
    expect(req.request.body.defaultCheckoutTime).toBe('11:00');
    expect(req.request.body.maximumBookingNights).toBeNull();
    req.flush({ id: 'setting-1', ...payload });
  });

  it('updates, gets, and deletes settings by id', () => {
    const payload = {
      hotelId: 'hotel-1',
      defaultCheckInTime: '15:00',
      defaultCheckoutTime: '12:00',
      earlyCheckInAllowed: true,
      lateCheckoutAllowed: true,
      minimumBookingNights: 2,
      maximumBookingNights: 5,
      advanceBookingDays: 30,
      sameDayBookingAllowed: false,
      autoRoomAssignment: false,
      overbookingAllowed: true,
      housekeepingRequiredBeforeCheckIn: true,
      defaultRoomStatusOnCheckout: 'Inspection',
      status: 'Active' as const,
    };

    service.getSetting('setting-1').subscribe(result => expect(result.id).toBe('setting-1'));
    let req = http.expectOne('/api/v1/property/hotel-operational-settings/setting-1');
    expect(req.request.method).toBe('GET');
    req.flush({ id: 'setting-1', ...payload });

    service.updateSetting('setting-1', payload).subscribe(result => expect(result.defaultCheckInTime).toBe('15:00'));
    req = http.expectOne('/api/v1/property/hotel-operational-settings/setting-1');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(payload);
    req.flush({ id: 'setting-1', ...payload });

    service.deleteSetting('setting-1').subscribe(result => expect(result).toBeNull());
    req = http.expectOne('/api/v1/property/hotel-operational-settings/setting-1');
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
