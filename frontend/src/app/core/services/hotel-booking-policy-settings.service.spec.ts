import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { HotelBookingPolicySettingsService } from './hotel-booking-policy-settings.service';
import type { HotelBookingPolicySettingsRequest } from '../models/hotel-booking-policy-settings.model';

describe('HotelBookingPolicySettingsService', () => {
  let service: HotelBookingPolicySettingsService;
  let http: HttpTestingController;

  const payload: HotelBookingPolicySettingsRequest = {
    hotelId: 'hotel-1',
    idProofRequired: true,
    idProofRequiredAt: 'CheckIn',
    minimumGuestAge: 18,
    childrenAllowed: true,
    childAgeLimit: 12,
    petsAllowed: false,
    smokingAllowed: false,
    unmarriedCouplesAllowed: true,
    localIdAllowed: true,
    defaultCancellationPolicyId: 101,
    defaultNoShowPolicyId: 102,
    termsAndConditions: ' Terms ',
    privacyPolicyText: ' Privacy ',
    status: 'Active',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [HotelBookingPolicySettingsService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(HotelBookingPolicySettingsService);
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
      '/api/v1/property/hotel-booking-policy-settings?page=2&size=8&search=grand&status=Active&sort=hotelName:asc'
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [{ id: 'setting-1', hotelId: 'hotel-1', hotelName: 'Atithi Grand', hotelCode: 'HTL001' }],
      totalCount: 1,
      page: 2,
      pageSize: 8,
    });
  });

  it('normalizes optional values when creating settings', () => {
    service
      .createSetting({
        ...payload,
        childrenAllowed: false,
        childAgeLimit: 12,
        defaultCancellationPolicyId: undefined,
        termsAndConditions: '  ',
      })
      .subscribe(result => expect(result.id).toBe('setting-1'));

    const req = http.expectOne('/api/v1/property/hotel-booking-policy-settings');
    expect(req.request.method).toBe('POST');
    expect(req.request.body.childAgeLimit).toBeNull();
    expect(req.request.body.defaultCancellationPolicyId).toBeNull();
    expect(req.request.body.termsAndConditions).toBeNull();
    req.flush({ id: 'setting-1', ...payload });
  });

  it('updates, gets, and deletes settings by id', () => {
    service.getSetting('setting-1').subscribe(result => expect(result.id).toBe('setting-1'));
    let req = http.expectOne('/api/v1/property/hotel-booking-policy-settings/setting-1');
    expect(req.request.method).toBe('GET');
    req.flush({ id: 'setting-1', ...payload });

    service.updateSetting('setting-1', payload).subscribe(result => expect(result.minimumGuestAge).toBe(18));
    req = http.expectOne('/api/v1/property/hotel-booking-policy-settings/setting-1');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.termsAndConditions).toBe('Terms');
    req.flush({ id: 'setting-1', ...payload });

    service.deleteSetting('setting-1').subscribe(result => expect(result).toBeNull());
    req = http.expectOne('/api/v1/property/hotel-booking-policy-settings/setting-1');
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
