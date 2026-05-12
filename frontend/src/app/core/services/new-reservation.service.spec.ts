import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { NewReservationService } from './new-reservation.service';
import type { NewReservationRequest } from '../models/new-reservation.model';

describe('NewReservationService', () => {
  let service: NewReservationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(NewReservationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts normalized expanded reservation create requests', () => {
    service.create(createRequest()).subscribe(response => expect(response.bookingNumber).toBe('BK-000123'));

    const request = http.expectOne('/api/v1/bookings');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(expect.objectContaining({
      bookingType: 'Phone',
      bookingSourceId: 2,
      paymentOption: 'PayAtHotel',
      bookingAction: 'ConfirmBooking',
      confirmBooking: true,
      sendEmail: true,
      sendSms: false,
      sendWhatsApp: false,
      sourceReferenceNumber: null,
      corporateCustomerId: null,
      travelAgentId: null,
      customer: expect.objectContaining({
        customerTypeId: 1,
        mobileNumber: '+91-9876543210',
      }),
      roomLines: [
        expect.objectContaining({
          lineNumber: 1,
          numberOfRooms: 1,
          extraBedRequired: false,
        }),
      ],
      guests: [
        expect.objectContaining({
          guestTypeId: 1,
          isPrimaryGuest: true,
        }),
      ],
    }));
    request.flush(createResponse());
  });

  it('posts confirm requests with payment and immediate check-in fields', () => {
    service.confirm('booking-1', {
      paymentStatus: 'Paid',
      paymentMethodId: 1,
      amountPaid: 5000,
      transactionReference: ' UPI-123 ',
      remarks: ' Paid ',
      confirmAndCheckIn: true,
      assignedRoomId: 'room-101',
    }).subscribe(response => expect(response.bookingStatus).toBe('Confirmed'));

    const request = http.expectOne('/api/v1/bookings/booking-1/confirm');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(expect.objectContaining({
      paymentStatus: 'Paid',
      paymentMethodId: 1,
      amountPaid: 5000,
      transactionReference: 'UPI-123',
      remarks: 'Paid',
      confirmAndCheckIn: true,
      assignedRoomId: 'room-101',
    }));
    request.flush({
      bookingId: 'booking-1',
      bookingNumber: 'BK-000123',
      bookingStatus: 'Confirmed',
      paymentStatus: 'Paid',
      paidAmount: 5000,
      balanceAmount: 0,
      message: 'Reservation confirmed successfully.',
    });
  });
});

function createRequest(): NewReservationRequest {
  return {
    hotelId: 'hotel-1',
    quoteId: '',
    availabilityOptionId: '',
    bookingType: 'Phone',
    bookingSourceId: 2,
    corporateCustomerId: '',
    travelAgentId: '',
    sourceReferenceNumber: '',
    roomTypeId: 'room-type-1',
    ratePlanId: 'rate-plan-1',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    adults: 2,
    children: 0,
    infants: 0,
    rooms: 1,
    totalRooms: 1,
    extraBeds: 0,
    currencyCode: 'INR',
    paymentOption: 'PayAtHotel',
    bookingAction: 'ConfirmBooking',
    confirmBooking: true,
    sendEmail: true,
    sendSms: false,
    sendWhatsApp: false,
    customer: {
      customerTypeId: 1,
      firstName: 'Asha',
      mobileNumber: ' +91-9876543210 ',
      isVip: false,
    },
    roomLines: [],
    guests: [
      {
        guestInputId: 1,
        guestTypeId: 1,
        firstName: 'Asha',
        isPrimary: true,
        isPrimaryGuest: true,
        isBooker: true,
        isPayer: true,
        identityVerified: false,
        isVip: false,
        documents: [],
      },
    ],
    payment: null,
  };
}

function createResponse() {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-000123',
    hotelId: 'hotel-1',
    customerId: 'customer-1',
    bookingStatus: 'Confirmed',
    paymentStatus: 'Unpaid',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    totalNights: 3,
    currencyCode: 'INR',
    subTotalAmount: 9000,
    discountAmount: 0,
    taxAmount: 1080,
    grandTotalAmount: 10080,
    paidAmount: 0,
    balanceAmount: 10080,
    refundDueAmount: 0,
    message: 'Reservation created successfully.',
  };
}
