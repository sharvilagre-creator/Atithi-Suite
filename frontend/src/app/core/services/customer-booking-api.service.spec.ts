import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CustomerBookingApiService } from './customer-booking-api.service';

describe('CustomerBookingApiService', () => {
  let service: CustomerBookingApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CustomerBookingApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses anonymous public routes for hotel search and quote', () => {
    service.searchHotels({
      destination: ' Goa ',
      adults: 2,
      children: undefined,
      rooms: 1,
      amenities: [' Pool ', ''],
      page: 1,
    }).subscribe(response => expect(response.items).toEqual([]));

    const search = http.expectOne(req =>
      req.url === '/api/v1/public/hotels' &&
      req.params.get('destination') === 'Goa' &&
      req.params.get('children') === '0' &&
      req.params.getAll('amenities')?.[0] === 'Pool'
    );
    expect(search.request.method).toBe('GET');
    search.flush({ items: [], totalCount: 0, page: 1, pageSize: 20 });

    service.quote({
      hotelId: 'hotel-1',
      roomTypeId: 'room-1',
      ratePlanId: 'rate-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      rooms: 1,
      promoCode: ' SUMMER10 ',
    }).subscribe();

    const quote = http.expectOne('/api/v1/public/bookings/quote');
    expect(quote.request.method).toBe('POST');
    expect(quote.request.body.promoCode).toBe('SUMMER10');
    expect(quote.request.body.children).toBe(0);
    quote.flush({});
  });

  it('uses authenticated customer routes for create, lookup, cancellation, and payments', () => {
    service.createBooking({
      hotelId: 'hotel-1',
      roomTypeId: 'room-1',
      ratePlanId: 'rate-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      rooms: 1,
      paymentOption: 'PayAtHotel',
      guest: { firstName: ' Asha ', mobileNumber: '+919876543210' },
    }).subscribe();
    const create = http.expectOne('/api/v1/customer/bookings');
    expect(create.request.method).toBe('POST');
    create.flush({});

    service.getBooking('booking-1').subscribe();
    const detail = http.expectOne('/api/v1/customer/bookings/booking-1');
    expect(detail.request.method).toBe('GET');
    detail.flush({});

    service.quoteCancellation('booking-1', { cancellationReason: ' Changed ' }).subscribe();
    const quoteCancel = http.expectOne('/api/v1/customer/bookings/booking-1/cancellation-quote');
    expect(quoteCancel.request.body.cancellationReason).toBe('Changed');
    quoteCancel.flush({});

    service.initiatePayment('booking-1', { paymentPurpose: 'BookingAdvance' }).subscribe();
    const payment = http.expectOne('/api/v1/customer/bookings/booking-1/payments/initiate');
    expect(payment.request.method).toBe('POST');
    payment.flush({});
  });
});
