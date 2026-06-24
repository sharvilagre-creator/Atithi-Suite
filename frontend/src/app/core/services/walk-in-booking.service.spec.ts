import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import type { WalkInBookingRequest } from '../models/walk-in-booking.model';
import { WalkInBookingService } from './walk-in-booking.service';

describe('WalkInBookingService', () => {
  let service: WalkInBookingService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(WalkInBookingService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts quote requests to the walk-in quote endpoint', () => {
    service.quote({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-11',
      adults: 1,
      children: 0,
      infants: 0,
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      extraBedRequired: false,
      extraBedCount: 0,
      paymentOption: 'PayAtHotel',
    }).subscribe(response => expect(response.grandTotal).toBe(5040));

    const request = http.expectOne('/api/v1/bookings/walk-in/quote');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(expect.objectContaining({
      adults: 1,
      children: 0,
      infants: 0,
      extraBedRequired: false,
      extraBedCount: 0,
      paymentOption: 'PayAtHotel',
    }));
    request.flush({
      quoteId: 'quote-1',
      currencyCode: 'INR',
      roomCharges: 4500,
      extraAdultCharge: 0,
      extraChildCharge: 0,
      extraBedCharge: 0,
      discount: 0,
      tax: 540,
      grandTotal: 5040,
      advanceRequired: 0,
      paidAmount: 0,
      balanceAmount: 5040,
      dailyRates: [],
    });
  });

  it('posts availability requests to the physical room availability endpoint', () => {
    service.checkAvailability({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-11',
      adults: 1,
      children: 0,
      infants: 0,
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
    }).subscribe(response => expect(response.availableRooms[0].roomNumber).toBe('101'));

    const request = http.expectOne('/api/v1/bookings/walk-in/check-availability');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(expect.objectContaining({
      hotelId: 'hotel-1',
      adults: 1,
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
    }));
    request.flush({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-11',
      nights: 1,
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      availableRooms: [
        {
          roomId: 'room-101',
          roomTypeId: 'room-type-1',
          roomNumber: '101',
          roomDisplayName: 'Deluxe Room 101',
          roomTypeName: 'Deluxe',
          occupancyStatus: 'Vacant',
          housekeepingStatus: 'Clean',
          maintenanceStatus: 'None',
          operationalStatus: 'Active',
          isAvailableForBooking: true,
        },
      ],
      message: 'Assignable rooms loaded successfully.',
    });
  });

  it('searches guests by mobile and document number', () => {
    service.searchGuests({
      hotelId: 'hotel-1',
      query: ' Raj Patel ',
      mobileNumber: ' +91 9876543210 ',
      documentNumber: ' AAD-1234 ',
    }).subscribe(response => expect(response[0].firstName).toBe('Raj'));

    const request = http.expectOne(req =>
      req.url === '/api/v1/guests/search'
      && req.params.get('hotelId') === 'hotel-1'
      && req.params.get('query') === 'Raj Patel'
      && req.params.get('mobileNumber') === '+91 9876543210'
      && req.params.get('documentNumber') === 'AAD-1234');
    expect(request.request.method).toBe('GET');
    request.flush([
      {
        customerId: 'customer-1',
        guestId: 'guest-1',
        firstName: 'Raj',
        isBlacklisted: false,
        documents: [],
      },
    ]);
  });

  it('posts normalized confirm and check-in payloads', () => {
    service.submit(createRequest()).subscribe(response => expect(response.bookingStatus).toBe('CheckedIn'));

    const request = http.expectOne('/api/v1/bookings/walk-in');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(expect.objectContaining({
      bookingType: 'WalkIn',
      bookingSourceId: 5,
      action: 'ConfirmAndCheckIn',
      roomId: 'room-101',
      adults: 1,
      guest: expect.objectContaining({
        firstName: 'Raj',
        mobileNumber: '+919876543210',
        customerTypeId: 1,
        guestTypeId: 1,
        country: 'India',
        documentFileStoragePath: '2026/06/proof.png',
      }),
      payment: expect.objectContaining({
        paymentOption: 'PayNow',
        paymentMethodId: 1,
        paymentMode: 'Cash',
        paymentAmount: 5040,
      }),
    }));
    request.flush({
      bookingId: 'booking-1',
      bookingNumber: 'BK-2026-000125',
      hotelId: 'hotel-1',
      guestId: 'guest-1',
      customerId: 'customer-1',
      roomId: 'room-101',
      roomNumber: '101',
      guestName: 'Raj Patel',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-11',
      nights: 1,
      currencyCode: 'INR',
      grandTotal: 5040,
      paidAmount: 5040,
      balanceAmount: 0,
      paymentStatus: 'Paid',
      bookingStatus: 'CheckedIn',
      viewUrl: '/admin/front-office/bookings/booking-1/view',
      message: 'Walk-in check-in completed.',
    });
  });

  it('preserves multi-room lines and holds in normalized submit payloads', () => {
    const payload = createRequest();
    payload.roomLines = [
      {
        lineNumber: 1,
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        roomId: 'room-101',
        adults: 1,
        children: 0,
        infants: 0,
        extraBedRequired: false,
        extraBedCount: 0,
      },
      {
        lineNumber: 2,
        roomTypeId: 'room-type-2',
        ratePlanId: 'rate-plan-2',
        roomId: 'room-301',
        adults: 1,
        children: 1,
        infants: 0,
        extraBedRequired: true,
        extraBedCount: 1,
      },
    ];
    payload.roomHolds = [
      { roomId: 'room-101', holdId: 'hold-101', holdToken: 'token-101' },
      { roomId: 'room-301', holdId: 'hold-301', holdToken: 'token-301' },
    ];

    service.submit(payload).subscribe(response => expect(response.bookingStatus).toBe('CheckedIn'));

    const request = http.expectOne('/api/v1/bookings/walk-in');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(expect.objectContaining({
      roomLines: [
        expect.objectContaining({ lineNumber: 1, roomTypeId: 'room-type-1', ratePlanId: 'rate-plan-1', roomId: 'room-101', adults: 1 }),
        expect.objectContaining({ lineNumber: 2, roomTypeId: 'room-type-2', ratePlanId: 'rate-plan-2', roomId: 'room-301', adults: 1, children: 1, extraBedRequired: true, extraBedCount: 1 }),
      ],
      roomHolds: [
        expect.objectContaining({ roomId: 'room-101', holdId: 'hold-101', holdToken: 'token-101' }),
        expect.objectContaining({ roomId: 'room-301', holdId: 'hold-301', holdToken: 'token-301' }),
      ],
    }));
    request.flush({
      bookingId: 'booking-1',
      bookingNumber: 'BK-2026-000125',
      hotelId: 'hotel-1',
      guestId: 'guest-1',
      customerId: 'customer-1',
      roomNumber: '101, 301',
      guestName: 'Raj Patel',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-11',
      nights: 1,
      currencyCode: 'INR',
      grandTotal: 5040,
      paidAmount: 5040,
      balanceAmount: 0,
      paymentStatus: 'Paid',
      bookingStatus: 'CheckedIn',
      viewUrl: '/admin/front-office/bookings/booking-1/view',
      message: 'Walk-in check-in completed.',
    });
  });

  it('uploads walk-in ID proof files with multipart form data', () => {
    const file = new File(['proof'], 'aadhaar.png', { type: 'image/png' });

    service.uploadIdProof(file, 'hotel-1').subscribe(response =>
      expect(response.fileUrl).toBe('/api/v1/bookings/walk-in/documents/hotel-1/2026/06/proof.png'));

    const request = http.expectOne(req =>
      req.url === '/api/v1/bookings/walk-in/document-upload' &&
      req.params.get('hotelId') === 'hotel-1');
    expect(request.request.method).toBe('POST');
    expect(request.request.body instanceof FormData).toBe(true);
    const uploaded = request.request.body.get('file') as File;
    expect(uploaded.name).toBe('aadhaar.png');
    expect(uploaded.type).toBe('image/png');
    request.flush({
      fileName: 'aadhaar.png',
      fileUrl: '/api/v1/bookings/walk-in/documents/hotel-1/2026/06/proof.png',
      fileStoragePath: 'hotel-1/2026/06/proof.png',
      contentType: 'image/png',
      fileSizeInBytes: 5,
    });
  });

  it('downloads protected walk-in ID proof files through HttpClient', () => {
    service.downloadIdProof('/api/v1/bookings/walk-in/documents/hotel-1/2026/06/proof.png')
      .subscribe(blob => expect(blob.size).toBe(5));

    const request = http.expectOne('/api/v1/bookings/walk-in/documents/hotel-1/2026/06/proof.png');
    expect(request.request.method).toBe('GET');
    expect(request.request.responseType).toBe('blob');
    request.flush(new Blob(['proof'], { type: 'image/png' }));
  });
});

function createRequest(): WalkInBookingRequest {
  return {
    hotelId: 'hotel-1',
    quoteId: '',
    bookingType: 'WalkIn',
    bookingSourceId: 0,
    checkInDate: '2026-05-10',
    checkInTime: '19:00',
    checkoutDate: '2026-05-11',
    adults: 1,
    children: 0,
    infants: 0,
    roomTypeId: 'room-type-1',
    ratePlanId: 'rate-plan-1',
    roomId: 'room-101',
    extraBedRequired: false,
    extraBedCount: 0,
    guest: {
      customerTypeId: 0,
      guestTypeId: 0,
      firstName: ' Raj ',
      lastName: ' Patel ',
      mobileNumber: ' +919876543210 ',
      nationality: '',
      country: '',
      documentTypeId: 1,
      documentNumber: ' XXXX-XXXX-1234 ',
      documentFileStoragePath: ' 2026/06/proof.png ',
    },
    payment: {
      paymentOption: 'PayNow',
      paymentMethodId: 1,
      paymentMode: 'Cash',
      paymentAmount: 5040,
      depositAmount: 0,
    },
    vehicleNumber: ' MH12AB1234 ',
    specialRequest: ' Quiet room preferred ',
    action: 'ConfirmAndCheckIn',
  };
}
