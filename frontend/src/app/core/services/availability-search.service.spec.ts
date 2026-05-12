import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AvailabilitySearchService } from './availability-search.service';

describe('AvailabilitySearchService', () => {
  let service: AvailabilitySearchService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AvailabilitySearchService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts normalized availability search requests', () => {
    service.search({
      hotelId: 'hotel-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      children: undefined,
      rooms: 1,
      roomTypeId: '',
      ratePlanId: '',
      promoCode: ' SUMMER10 ',
    }).subscribe(response => expect(response.items).toEqual([]));

    const request = http.expectOne('/api/v1/availability/search');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      hotelId: 'hotel-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      children: 0,
      rooms: 1,
      roomTypeId: null,
      ratePlanId: null,
      promoCode: 'SUMMER10',
    });
    request.flush({
      hotelId: 'hotel-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      nights: 3,
      roomsRequested: 1,
      adults: 2,
      children: 0,
      currencyCode: 'INR',
      promo: null,
      items: [],
      message: 'No rooms are available for the selected stay.',
    });
  });
});
