import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { authInterceptor } from '../auth/auth.interceptor';
import { languageInterceptor } from '../http/language.interceptor';
import { LanguageService } from './language.service';
import { CustomerBookingApiService } from './customer-booking-api.service';
import { CustomerMobileService } from './customer-mobile.service';
import type { CustomerBookingCreateRequest, PublicHotelSummary, PublicRoomType } from '../models/customer-api.model';

describe('CustomerBookingApiService', () => {
  let service: CustomerBookingApiService;
  let auth: AuthService;
  let language: LanguageService;
  let mobile: CustomerMobileService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.removeItem('atithi.language');
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([languageInterceptor, authInterceptor])),
        provideHttpClientTesting(),
        { provide: Router, useValue: { navigate: vi.fn(), url: '/' } },
      ],
    });
    service = TestBed.inject(CustomerBookingApiService);
    auth = TestBed.inject(AuthService);
    language = TestBed.inject(LanguageService);
    mobile = TestBed.inject(CustomerMobileService);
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
    expect(create.request.body.termsAccepted).toBe(false);
    create.flush({});

    service.createOnlineBooking({
      hotelId: 'hotel-1',
      roomTypeId: 'room-1',
      ratePlanId: 'rate-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      rooms: 1,
      paymentOption: 'PayNow',
      gatewayProviderCode: ' RAZORPAY ',
      idempotencyKey: ' idem-1 ',
      guest: { firstName: ' Asha ', mobileNumber: '+919876543210' },
    }).subscribe();
    const online = http.expectOne('/api/v1/customer/bookings/online');
    expect(online.request.method).toBe('POST');
    expect(online.request.body.gatewayProviderCode).toBe('RAZORPAY');
    expect(online.request.body.idempotencyKey).toBe('idem-1');
    expect(online.request.body.termsAccepted).toBe(true);
    online.flush({});

    service.getBooking('booking-1').subscribe();
    const detail = http.expectOne('/api/v1/customer/bookings/booking-1');
    expect(detail.request.method).toBe('GET');
    detail.flush({});

    service.quoteCancellation('booking-1', { cancellationReason: ' Changed ' }).subscribe();
    const quoteCancel = http.expectOne('/api/v1/customer/bookings/booking-1/cancel-quote');
    expect(quoteCancel.request.body.cancellationReason).toBe('Changed');
    quoteCancel.flush({});

    service.initiatePayment('booking-1', { paymentPurpose: 'BookingAdvance' }).subscribe();
    const payment = http.expectOne('/api/v1/customer/bookings/booking-1/payments/initiate');
    expect(payment.request.method).toBe('POST');
    payment.flush({});

    service.createPaymentSession('booking-1', { paymentPurpose: 'BookingPayment', gatewayProviderCode: 'RAZORPAY' }).subscribe();
    const session = http.expectOne('/api/v1/customer/bookings/booking-1/payment-session');
    expect(session.request.method).toBe('POST');
    session.flush({});

    service.getPaymentStatus('booking-1').subscribe();
    const status = http.expectOne('/api/v1/customer/bookings/booking-1/payment-status');
    expect(status.request.method).toBe('GET');
    status.flush({});

    service.getPaymentSession('session-1').subscribe();
    const sessionLookup = http.expectOne('/api/v1/customer/payment-sessions/session-1');
    expect(sessionLookup.request.method).toBe('GET');
    sessionLookup.flush({});
  });

  it('unwraps customer API envelopes while tolerating legacy raw responses', () => {
    service.searchHotels({ destination: 'Pune', adults: 2, rooms: 1 }).subscribe(response => {
      expect(response.items[0]?.hotelName).toBe('Shiv Sai');
    });

    const search = http.expectOne(req =>
      req.url === '/api/v1/public/hotels' &&
      req.params.get('destination') === 'Pune' &&
      req.params.get('adults') === '2' &&
      req.params.get('children') === '0' &&
      req.params.get('rooms') === '1'
    );
    search.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        items: [{ hotelId: 'hotel-1', hotelName: 'Shiv Sai', currencyCode: 'INR', lowestPricePerNight: 1200, imageUrls: [], amenities: [], payAtHotelAvailable: true, onlinePaymentAvailable: true }],
        totalCount: 1,
        page: 1,
        pageSize: 20,
      },
      traceId: 'trace-1',
    });

    service.getTheme().subscribe(response => {
      expect(response.primaryColor).toBe('#0f766e');
    });

    const theme = http.expectOne('/api/v1/public/theme');
    theme.flush({ primaryColor: '#0f766e', secondaryColor: '#f59e0b', buttonRadius: '6px', fontFamily: 'Inter' });
  });

  it('builds language-aware SEO metadata with stable English slugs', () => {
    const hotel: PublicHotelSummary = {
      hotelId: 'hotel-1',
      slug: 'atithi-grand-pune',
      hotelName: 'Localized Atithi Grand',
      description: 'Localized hotel content.',
      languageCode: 'mr-IN',
      translationFallbackUsed: false,
      seoTitle: 'Localized Hotel SEO',
      seoDescription: 'Localized hotel SEO description.',
      currencyCode: 'INR',
      lowestPricePerNight: 4200,
      imageUrls: [],
      amenities: [],
      payAtHotelAvailable: true,
      onlinePaymentAvailable: true,
    };
    const room: PublicRoomType = {
      roomTypeId: 'room-1',
      hotelId: 'hotel-1',
      slug: 'deluxe-room',
      roomTypeName: 'Localized Deluxe Room',
      description: 'Localized room content.',
      languageCode: 'mr-IN',
      translationFallbackUsed: true,
      seoTitle: 'Localized Room SEO',
      seoDescription: 'Localized room SEO description.',
      baseOccupancy: 2,
      maxOccupancy: 3,
      maxAdults: 2,
      maxChildren: 1,
      baseRate: 4200,
      availableRooms: 4,
      imageUrls: [],
      amenities: [],
      ratePlans: [],
    };

    expect(service.buildHotelSeoMetadata(hotel)).toEqual({
      title: 'Localized Hotel SEO',
      description: 'Localized hotel SEO description.',
      slug: 'atithi-grand-pune',
      languageCode: 'mr-IN',
      translationFallbackUsed: false,
    });
    expect(service.buildRoomSeoMetadata(room, hotel)).toEqual({
      title: 'Localized Room SEO',
      description: 'Localized room SEO description.',
      slug: 'deluxe-room',
      languageCode: 'mr-IN',
      translationFallbackUsed: true,
    });
  });

  it('loads public hotel, room, theme, language, and review endpoints through envelopes', () => {
    service.getHotel('hotel-1').subscribe(response => {
      expect(response.hotelName).toBe('Shiv Sai');
      expect(response.roomTypes[0]?.roomTypeName).toBe('Deluxe');
    });
    const hotel = http.expectOne('/api/v1/public/hotels/hotel-1');
    expect(hotel.request.method).toBe('GET');
    hotel.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        hotelId: 'hotel-1',
        hotelName: 'Shiv Sai',
        currencyCode: 'INR',
        lowestPricePerNight: 1200,
        imageUrls: [],
        amenities: [],
        payAtHotelAvailable: true,
        onlinePaymentAvailable: true,
        checkInTime: '14:00',
        checkOutTime: '11:00',
        roomTypes: [{ roomTypeId: 'room-1', hotelId: 'hotel-1', roomTypeName: 'Deluxe', baseOccupancy: 2, maxOccupancy: 3, maxAdults: 2, maxChildren: 1, baseRate: 1200, availableRooms: 4, imageUrls: [], amenities: [], ratePlans: [] }],
        policies: ['Flexible cancellation'],
      },
    });

    service.getHotelRooms('hotel-1').subscribe(response => expect(response[0]?.roomTypeId).toBe('room-1'));
    const rooms = http.expectOne('/api/v1/public/hotels/hotel-1/rooms');
    rooms.flush({ success: true, message: '', messageCode: 'OK', data: [{ roomTypeId: 'room-1', hotelId: 'hotel-1', roomTypeName: 'Deluxe', baseOccupancy: 2, maxOccupancy: 3, maxAdults: 2, maxChildren: 1, baseRate: 1200, availableRooms: 4, imageUrls: [], amenities: [], ratePlans: [] }] });

    service.getRoom('hotel-1', 'room-1').subscribe(response => expect(response.roomTypeName).toBe('Deluxe'));
    const room = http.expectOne('/api/v1/public/hotels/hotel-1/rooms/room-1');
    room.flush({ success: true, message: '', messageCode: 'OK', data: { roomTypeId: 'room-1', hotelId: 'hotel-1', roomTypeName: 'Deluxe', baseOccupancy: 2, maxOccupancy: 3, maxAdults: 2, maxChildren: 1, baseRate: 1200, availableRooms: 4, imageUrls: [], amenities: [], ratePlans: [] } });

    service.getHotelAmenities('hotel-1').subscribe(response => expect(response).toEqual(['Wi-Fi']));
    http.expectOne('/api/v1/public/hotels/hotel-1/amenities').flush({ success: true, message: '', messageCode: 'OK', data: ['Wi-Fi'] });

    service.getHotelPolicies('hotel-1').subscribe(response => expect(response).toEqual(['No smoking']));
    http.expectOne('/api/v1/public/hotels/hotel-1/policies').flush({ success: true, message: '', messageCode: 'OK', data: ['No smoking'] });

    service.getHotelGallery('hotel-1').subscribe(response => expect(response[0]).toBe('/hotel.jpg'));
    http.expectOne('/api/v1/public/hotels/hotel-1/gallery').flush({ success: true, message: '', messageCode: 'OK', data: ['/hotel.jpg'] });

    service.getHotelTheme('hotel-1').subscribe(response => expect(response.secondaryColor).toBe('#f59e0b'));
    http.expectOne('/api/v1/public/hotels/hotel-1/theme').flush({ success: true, message: '', messageCode: 'OK', data: { primaryColor: '#0f766e', secondaryColor: '#f59e0b', buttonRadius: '6px', fontFamily: 'Inter' } });

    service.getSiteConfig().subscribe(response => expect(response.defaultLanguage).toBe('en-IN'));
    http.expectOne('/api/v1/public/site-config').flush({ success: true, message: '', messageCode: 'OK', data: { defaultLanguage: 'en-IN', defaultCurrency: 'INR', supportedLanguages: [], features: { onlinePayment: true, payAtHotel: true, documentUpload: true, reviews: true, marathiLanguage: true } } });

    service.getLanguages().subscribe(response => expect(response[0]?.languageCode).toBe('en-IN'));
    http.expectOne('/api/v1/public/languages').flush({ success: true, message: '', messageCode: 'OK', data: [{ languageCode: 'en-IN', displayName: 'English', isDefault: true }] });

    service.getHotelReviews('hotel-1').subscribe(response => expect(response.totalReviews).toBe(1));
    http.expectOne('/api/v1/public/hotels/hotel-1/reviews').flush({ success: true, message: '', messageCode: 'OK', data: { averageRating: 4.5, totalReviews: 1, recentReviews: [{ reviewId: 'review-1', hotelId: 'hotel-1', reviewerName: 'Asha', rating: 5, submittedOnUtc: '2026-05-30T00:00:00Z' }] } });
  });

  it('normalizes public availability and quote requests and unwraps empty states', () => {
    service.searchAvailability({
      hotelId: 'hotel-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      children: undefined,
      rooms: 1,
      roomTypeId: ' room-1 ',
      ratePlanId: ' rate-1 ',
      promoCode: ' SUMMER10 ',
    }).subscribe(response => expect(response.options).toEqual([]));

    const availability = http.expectOne('/api/v1/public/availability/search');
    expect(availability.request.body.children).toBe(0);
    expect(availability.request.body.roomTypeId).toBe('room-1');
    expect(availability.request.body.ratePlanId).toBe('rate-1');
    expect(availability.request.body.promoCode).toBe('SUMMER10');
    availability.flush({ success: true, message: '', messageCode: 'OK', data: { hotelId: 'hotel-1', checkInDate: '2026-06-01', checkoutDate: '2026-06-04', nights: 3, roomsRequested: 1, adults: 2, children: 0, currencyCode: 'INR', options: [], message: '' } });

    service.quote({
      hotelId: 'hotel-1',
      roomTypeId: 'room-1',
      ratePlanId: 'rate-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      children: undefined,
      rooms: 1,
      extraBeds: undefined,
      availabilityOptionId: ' option-1 ',
    }).subscribe(response => expect(response.quoteId).toBe('quote-1'));

    const quote = http.expectOne('/api/v1/public/bookings/quote');
    expect(quote.request.body.children).toBe(0);
    expect(quote.request.body.extraBeds).toBe(0);
    expect(quote.request.body.availabilityOptionId).toBe('option-1');
    quote.flush({ success: true, message: '', messageCode: 'OK', data: { optionId: 'option-1', quoteId: 'quote-1', hotelId: 'hotel-1', roomTypeId: 'room-1', roomTypeName: 'Deluxe', ratePlanId: 'rate-1', ratePlanName: 'BAR', availableRooms: 4, nights: 3, rooms: 1, adults: 2, children: 0, extraBeds: 0, currencyCode: 'INR', roomCharges: 3600, discountAmount: 0, taxAmount: 432, grandTotalAmount: 4032, advanceRequiredAmount: 0, balanceAmount: 4032 } });
  });

  it('normalizes mixed room-line quote and create payloads', () => {
    const roomLines = [
      {
        roomTypeId: ' room-deluxe ',
        ratePlanId: ' rate-deluxe ',
        rooms: 1,
        adults: 2,
        children: undefined,
        availabilityOptionId: ' option-deluxe ',
        quoteToken: ' quote-deluxe ',
      },
      {
        roomTypeId: ' room-suite ',
        ratePlanId: ' rate-suite ',
        rooms: 1,
        adults: 2,
        children: 1,
        extraBeds: 1,
        availabilityOptionId: ' option-suite ',
        quoteToken: ' quote-suite ',
      },
    ];

    service.quote({
      hotelId: 'hotel-1',
      roomTypeId: 'room-deluxe',
      ratePlanId: 'rate-deluxe',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 4,
      children: 1,
      rooms: 2,
      roomLines,
    }).subscribe();

    const quote = http.expectOne('/api/v1/public/bookings/quote');
    expect(quote.request.body.roomLines).toEqual([
      expect.objectContaining({ lineNumber: 1, roomTypeId: 'room-deluxe', ratePlanId: 'rate-deluxe', children: 0, extraBeds: 0, availabilityOptionId: 'option-deluxe', quoteToken: 'quote-deluxe' }),
      expect.objectContaining({ lineNumber: 2, roomTypeId: 'room-suite', ratePlanId: 'rate-suite', children: 1, extraBeds: 1, availabilityOptionId: 'option-suite', quoteToken: 'quote-suite' }),
    ]);
    quote.flush({ success: true, message: '', messageCode: 'OK', data: { optionId: 'multi', quoteId: 'multi', hotelId: 'hotel-1', roomTypeId: 'room-deluxe', roomTypeName: 'Deluxe', ratePlanId: 'rate-deluxe', ratePlanName: 'BAR', availableRooms: 2, nights: 3, rooms: 2, adults: 4, children: 1, extraBeds: 1, currencyCode: 'INR', roomCharges: 36000, discountAmount: 0, taxAmount: 4320, grandTotalAmount: 40320, advanceRequiredAmount: 0, balanceAmount: 40320, roomLines: [] } });

    service.createBooking({
      ...createBookingRequest(),
      roomLines,
      adults: 4,
      children: 1,
      rooms: 2,
      extraBeds: 1,
    }).subscribe();

    const create = http.expectOne('/api/v1/customer/bookings');
    expect(create.request.body.roomLines).toEqual([
      expect.objectContaining({ lineNumber: 1, roomTypeId: 'room-deluxe', ratePlanId: 'rate-deluxe', children: 0, extraBeds: 0, availabilityOptionId: 'option-deluxe', quoteToken: 'quote-deluxe' }),
      expect.objectContaining({ lineNumber: 2, roomTypeId: 'room-suite', ratePlanId: 'rate-suite', children: 1, extraBeds: 1, availabilityOptionId: 'option-suite', quoteToken: 'quote-suite' }),
    ]);
    create.flush({ success: true, message: '', messageCode: 'OK', data: bookingResponse() });
  });

  it('surfaces public validation and rate-limit error envelopes', () => {
    const validationError = vi.fn();
    service.searchHotels({ destination: '', adults: 0, rooms: 1 }).subscribe({ next: vi.fn(), error: validationError });
    const search = http.expectOne(req => req.url === '/api/v1/public/hotels' && req.params.get('adults') === '0');
    search.flush({ success: false, message: 'Request is invalid.', messageCode: 'VALIDATION_ERROR', errors: { adults: ['Adults must be at least 1.'] }, traceId: 'trace-1' }, { status: 400, statusText: 'Bad Request' });
    expect(validationError).toHaveBeenCalled();
    expect(validationError.mock.calls[0][0].error.messageCode).toBe('VALIDATION_ERROR');
    expect(validationError.mock.calls[0][0].error.errors.adults[0]).toBe('Adults must be at least 1.');

    const rateLimitError = vi.fn();
    service.searchAvailability({
      hotelId: 'hotel-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      rooms: 1,
    }).subscribe({ next: vi.fn(), error: rateLimitError });
    const availability = http.expectOne('/api/v1/public/availability/search');
    availability.flush({ success: false, message: 'Too many requests.', messageCode: 'RATE_LIMITED', errors: {}, traceId: 'trace-2' }, { status: 429, statusText: 'Too Many Requests' });
    expect(rateLimitError).toHaveBeenCalled();
    expect(rateLimitError.mock.calls[0][0].status).toBe(429);
    expect(rateLimitError.mock.calls[0][0].error.messageCode).toBe('RATE_LIMITED');
  });

  it('sends the selected Accept-Language through the shared interceptor', () => {
    language.setLanguage('mr-IN');

    service.searchAvailability({
      hotelId: 'hotel-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-02',
      adults: 2,
      rooms: 1,
    }).subscribe();

    const request = http.expectOne('/api/v1/public/availability/search');
    expect(request.request.headers.get('Accept-Language')).toBe('mr-IN');
    request.flush({ hotelId: 'hotel-1', checkInDate: '2026-06-01', checkoutDate: '2026-06-02', nights: 1, roomsRequested: 1, adults: 2, children: 0, currencyCode: 'INR', options: [], message: '' });
  });

  it('adds Idempotency-Key headers for customer mutation replays', () => {
    service.createBooking({
      hotelId: 'hotel-1',
      roomTypeId: 'room-1',
      ratePlanId: 'rate-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      rooms: 1,
      paymentOption: 'PayAtHotel',
      idempotencyKey: ' create-key ',
      guest: { firstName: 'Asha', mobileNumber: '+919876543210' },
    }).subscribe();
    const create = http.expectOne('/api/v1/customer/bookings');
    expect(create.request.headers.get('Idempotency-Key')).toBe('create-key');
    create.flush({});

    service.cancelBooking('booking-1', { rowVersion: 'rv', cancellationReason: 'Changed', idempotencyKey: ' cancel-key ' }).subscribe();
    const cancel = http.expectOne('/api/v1/customer/bookings/booking-1/cancel');
    expect(cancel.request.headers.get('Idempotency-Key')).toBe('cancel-key');
    cancel.flush({});

    service.initiatePayment('booking-1', { paymentPurpose: 'BookingAdvance', idempotencyKey: ' pay-key ' }).subscribe();
    const payment = http.expectOne('/api/v1/customer/bookings/booking-1/payments/initiate');
    expect(payment.request.headers.get('Idempotency-Key')).toBe('pay-key');
    payment.flush({});

    service.submitReview('booking-1', { rating: 5, title: 'Great', idempotencyKey: ' review-key ' }).subscribe();
    const review = http.expectOne('/api/v1/customer/bookings/booking-1/review');
    expect(review.request.headers.get('Idempotency-Key')).toBe('review-key');
    review.flush({});
  });

  it('creates pay-at-hotel bookings with quote tokens, normalized payloads, and idempotency headers', () => {
    service.createBooking({
      ...createBookingRequest(),
      availabilityOptionId: ' option-1 ',
      quoteToken: ' quote-token-1 ',
      idempotencyKey: ' booking-key-1 ',
      guest: {
        firstName: ' Asha ',
        lastName: ' Patel ',
        email: ' asha@example.test ',
        mobileNumber: ' +919876543210 ',
      },
      additionalGuests: [{ firstName: ' Rohan ', lastName: ' Patel ', age: 9 }],
      specialRequests: ' High floor ',
    }).subscribe(response => {
      expect(response.bookingId).toBe('booking-1');
      expect(response.bookingNumber).toBe('BK-0001');
    });

    const create = http.expectOne('/api/v1/customer/bookings');
    expect(create.request.method).toBe('POST');
    expect(create.request.headers.get('Idempotency-Key')).toBe('booking-key-1');
    expect(create.request.body).toMatchObject({
      availabilityOptionId: 'option-1',
      quoteToken: 'quote-token-1',
      paymentOption: 'PayAtHotel',
      termsAccepted: false,
      children: 0,
      infants: 0,
      extraBeds: 0,
      sendEmail: true,
      sendSms: false,
      sendWhatsApp: false,
      specialRequests: 'High floor',
      guest: {
        firstName: 'Asha',
        lastName: 'Patel',
        email: 'asha@example.test',
        mobileNumber: '+919876543210',
      },
      additionalGuests: [{ firstName: 'Rohan', lastName: 'Patel', age: 9 }],
    });
    create.flush({
      success: true,
      message: 'Booking confirmed',
      messageCode: 'BOOKING_CREATED',
      data: bookingResponse(),
      traceId: 'trace-create',
    });
  });

  it('defaults online booking requests to PayNow with accepted terms and gateway idempotency', () => {
    service.createOnlineBooking({
      ...createBookingRequest(),
      paymentOption: 'PayAtHotel',
      gatewayProviderCode: ' RAZORPAY ',
      idempotencyKey: ' online-key-1 ',
    }).subscribe(response => {
      expect(response.paymentSession?.provider).toBe('RAZORPAY');
    });

    const online = http.expectOne('/api/v1/customer/bookings/online');
    expect(online.request.method).toBe('POST');
    expect(online.request.headers.get('Idempotency-Key')).toBe('online-key-1');
    expect(online.request.body.paymentOption).toBe('PayNow');
    expect(online.request.body.termsAccepted).toBe(true);
    expect(online.request.body.gatewayProviderCode).toBe('RAZORPAY');
    online.flush({
      success: true,
      message: 'Payment session created',
      messageCode: 'BOOKING_PENDING_PAYMENT',
      data: {
        ...bookingResponse(),
        bookingStatus: 'PendingPayment',
        paymentSession: {
          paymentSessionId: 'session-1',
          bookingId: 'booking-1',
          provider: 'RAZORPAY',
          amountDue: 4032,
          amountInSubUnits: 403200,
          currencyCode: 'INR',
          providerName: 'Razorpay',
          status: 'Created',
          expiresOnUtc: '2026-06-01T12:00:00Z',
        },
      },
    });
  });

  it('surfaces booking validation, stale quote, and conflict error envelopes', () => {
    const validationError = vi.fn();
    service.createBooking(createBookingRequest()).subscribe({ next: vi.fn(), error: validationError });
    const validation = http.expectOne('/api/v1/customer/bookings');
    validation.flush({
      success: false,
      message: 'Request is invalid.',
      messageCode: 'VALIDATION_ERROR',
      errors: [{ code: 'Required', field: 'guest.mobileNumber', message: 'Mobile number is required.' }],
      traceId: 'trace-validation',
    }, { status: 400, statusText: 'Bad Request' });
    expect(validationError).toHaveBeenCalled();
    expect(validationError.mock.calls[0][0].status).toBe(400);
    expect(validationError.mock.calls[0][0].error.messageCode).toBe('VALIDATION_ERROR');

    const staleQuoteError = vi.fn();
    service.createBooking({
      ...createBookingRequest(),
      quoteToken: 'stale-quote',
      idempotencyKey: 'stale-key',
    }).subscribe({ next: vi.fn(), error: staleQuoteError });
    const staleQuote = http.expectOne('/api/v1/customer/bookings');
    staleQuote.flush({
      success: false,
      message: 'This quote is no longer valid. Please refresh the price.',
      messageCode: 'STALE_QUOTE',
      errors: [],
      traceId: 'trace-stale',
    }, { status: 409, statusText: 'Conflict' });
    expect(staleQuoteError).toHaveBeenCalled();
    expect(staleQuoteError.mock.calls[0][0].status).toBe(409);
    expect(staleQuoteError.mock.calls[0][0].error.messageCode).toBe('STALE_QUOTE');

    const soldOutError = vi.fn();
    service.createBooking({
      ...createBookingRequest(),
      idempotencyKey: 'sold-out-key',
    }).subscribe({ next: vi.fn(), error: soldOutError });
    const soldOut = http.expectOne('/api/v1/customer/bookings');
    soldOut.flush({
      success: false,
      message: 'The selected room is no longer available.',
      messageCode: 'ROOM_UNAVAILABLE',
      errors: [],
      traceId: 'trace-conflict',
    }, { status: 409, statusText: 'Conflict' });
    expect(soldOutError).toHaveBeenCalled();
    expect(soldOutError.mock.calls[0][0].status).toBe(409);
    expect(soldOutError.mock.calls[0][0].error.messageCode).toBe('ROOM_UNAVAILABLE');
  });

  it('adds customer auth headers without crossing into admin endpoints', () => {
    auth.currentUser.set({
      userId: 'customer-user',
      name: 'Customer Guest',
      role: 'Customer',
      roles: ['Customer'],
      roleCodes: ['CUSTOMER'],
      userType: 'Customer',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'customer-token',
    });

    service.listBookings({ page: 2 }).subscribe();
    const list = http.expectOne(req => req.url === '/api/v1/customer/bookings' && req.params.get('page') === '2');
    expect(list.request.headers.get('Authorization')).toBe('Bearer customer-token');
    expect(list.request.url.startsWith('/api/v1/admin')).toBe(false);
    list.flush({ items: [], totalCount: 0, page: 2, pageSize: 20 });

    service.createPaymentSession('booking-1', { paymentPurpose: 'BookingPayment' }).subscribe();
    const payment = http.expectOne('/api/v1/customer/bookings/booking-1/payment-session');
    expect(payment.request.headers.get('Authorization')).toBe('Bearer customer-token');
    expect(payment.request.url).not.toContain('/api/v1/admin');
    payment.flush({});
  });

  it('uses mobile headers for mobile API calls and keeps them out of booking endpoints', () => {
    mobile.registerDevice({
      deviceId: ' device-1 ',
      deviceToken: ' token-1 ',
      platform: ' Android ',
      appVersion: ' 1.2.3 ',
    }, {
      appVersion: '1.2.3',
      deviceId: 'device-1',
      platform: 'Android',
    }).subscribe();

    const register = http.expectOne('/api/v1/mobile/devices/register');
    expect(register.request.headers.get('X-App-Version')).toBe('1.2.3');
    expect(register.request.headers.get('X-Device-Id')).toBe('device-1');
    expect(register.request.headers.get('X-Platform')).toBe('Android');
    expect(register.request.body.deviceId).toBe('device-1');
    register.flush({ deviceRegistrationId: 'registration-1', deviceToken: 'token-1', platform: 'Android', isActive: true, lastSeenOnUtc: '2026-05-30T00:00:00Z' });

    service.getBooking('booking-1').subscribe();
    const booking = http.expectOne('/api/v1/customer/bookings/booking-1');
    expect(booking.request.headers.has('X-App-Version')).toBe(false);
    expect(booking.request.url).not.toContain('/api/v1/admin');
    booking.flush({});
  });
});

function createBookingRequest(): CustomerBookingCreateRequest {
  return {
    hotelId: 'hotel-1',
    roomTypeId: 'room-1',
    ratePlanId: 'rate-1',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    adults: 2,
    children: undefined,
    infants: undefined,
    rooms: 1,
    extraBeds: undefined,
    paymentOption: 'PayAtHotel',
    guest: {
      firstName: 'Asha',
      mobileNumber: '+919876543210',
    },
  };
}

function bookingResponse() {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-0001',
    hotelId: 'hotel-1',
    hotelName: 'Shiv Sai',
    roomTypeId: 'room-1',
    roomTypeName: 'Deluxe',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    nights: 3,
    rooms: 1,
    guests: 2,
    bookingStatus: 'Confirmed',
    paymentStatus: 'Pending',
    currencyCode: 'INR',
    grandTotalAmount: 4032,
    paidAmount: 0,
    balanceAmount: 4032,
    refundDueAmount: 0,
    rowVersion: 'rv-1',
    roomLines: [],
    payments: [],
    documents: [],
    actions: [],
    message: 'Booking confirmed',
  };
}
