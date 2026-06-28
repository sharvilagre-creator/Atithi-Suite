import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import type { BookingDraft } from '../../core/models/booking.model';
import type { CustomerPaymentSession } from '../../core/models/customer-api.model';
import type { Booking } from '../../core/models/customer-hotel.model';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { BookingComponent } from './booking.component';

describe('BookingComponent', () => {
  afterEach(() => {
    delete window.Razorpay;
    document.querySelectorAll('script[data-razorpay-checkout="true"]').forEach(script => script.remove());
  });

  it('shows an empty state when no room has been selected', async () => {
    const { fixture } = await setup(null);

    expect(fixture.nativeElement.textContent).toContain('Choose a room first');
  });

  it('shows required validation messages for an incomplete checkout form', async () => {
    const { fixture } = await setup(draft());

    fixture.componentInstance.submit();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('First name is required.');
    expect(text).toContain('Last name is required.');
    expect(text).toContain('Enter a valid email.');
    expect(text).toContain('Phone is required.');
    expect(text).toContain('Accept the booking terms to continue.');
  });

  it('sends guest details, terms, selected payment option, and promo code when confirming', async () => {
    const { fixture, draftService, hotelService, router } = await setup(draft());

    fixture.componentInstance.form.patchValue({
      firstName: 'Aarav',
      lastName: 'Sharma',
      email: 'aarav@example.com',
      phone: '+919876543210',
      specialRequests: 'Late arrival',
      paymentMethod: 'UPI',
      promoCode: 'SUNSET10',
      termsAccepted: true,
    });
    fixture.componentInstance.submit();

    expect(hotelService.createBooking).toHaveBeenCalledWith(
      expect.objectContaining({ hotelId: 'hotel-1' }),
      {
        firstName: 'Aarav',
        lastName: 'Sharma',
        email: 'aarav@example.com',
        phone: '+919876543210',
        specialRequests: 'Late arrival',
      },
      'UPI',
      [],
      'SUNSET10',
      true
    );
    expect(draftService.clear).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'SDA-100001']);
  });

  it('supports pay-at-hotel booking submission after terms acceptance', async () => {
    const { fixture, hotelService } = await setup(draft());

    fixture.componentInstance.form.patchValue({
      firstName: 'Aarav',
      lastName: 'Sharma',
      email: 'aarav@example.com',
      phone: '+919876543210',
      paymentMethod: 'Pay at hotel',
      termsAccepted: true,
    });
    fixture.componentInstance.submit();

    expect(hotelService.createBooking).toHaveBeenCalledWith(
      expect.any(Object),
      expect.objectContaining({ firstName: 'Aarav' }),
      'Pay at hotel',
      [],
      '',
      true
    );
  });

  it('opens Pay Now checkout with server payment-session details and handles gateway return states', async () => {
    const gateway = installRazorpayMock();
    const onlineBooking = bookingWithPaymentSession(paymentSession());
    const { fixture, hotelService, customerApi, router } = await setup(draft(), undefined, onlineBooking);

    fixture.componentInstance.form.patchValue({
      ...validForm(),
      paymentMethod: 'Online payment',
    });
    fixture.componentInstance.submit();
    await settle(fixture);

    expect(hotelService.createBooking).toHaveBeenCalledWith(
      expect.any(Object),
      expect.objectContaining({ email: 'aarav@example.com' }),
      'Online payment',
      [],
      '',
      true
    );
    expect(gateway.Razorpay).toHaveBeenCalledOnce();
    expect(gateway.options.amount).toBe(236000);
    expect(gateway.options.currency).toBe('INR');
    expect(gateway.options.order_id).toBe('order_123');
    expect(gateway.options.prefill.email).toBe('aarav@example.com');
    expect(gateway.widget.open).toHaveBeenCalledOnce();
    expect(router.navigate).not.toHaveBeenCalled();

    gateway.options.handler({
      razorpay_payment_id: 'pay_123',
      razorpay_order_id: 'order_123',
      razorpay_signature: 'sig_123',
    });
    await settle(fixture);
    expect(customerApi.confirmPayment).toHaveBeenCalledWith('booking-1', {
      paymentSessionId: 'session-1',
      providerPaymentId: 'pay_123',
      providerOrderId: 'order_123',
      providerSignature: 'sig_123',
    });
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'verifying' },
    });

    gateway.options.modal.ondismiss();
    await Promise.resolve();
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'pending' },
    });

    gateway.triggerFailed();
    await Promise.resolve();
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'failed' },
    });
  });

  it('routes Pay Now bookings to pending verification when checkout options are unavailable', async () => {
    const { fixture, router } = await setup(draft(), undefined, bookingWithPaymentSession({
      ...paymentSession(),
      checkoutOptions: null,
    }));

    fixture.componentInstance.form.patchValue({
      ...validForm(),
      paymentMethod: 'Online payment',
    });
    fixture.componentInstance.submit();
    await settle(fixture);

    expect(router.navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'pending' },
    });
  });

  it('shows stale quote and unavailable room conflicts from booking creation', async () => {
    const stale = await setup(draft(), 'This quote is no longer valid. Please refresh the price.');

    stale.fixture.componentInstance.form.patchValue(validForm());
    stale.fixture.componentInstance.submit();
    stale.fixture.detectChanges();

    expect(stale.fixture.nativeElement.textContent).toContain('This quote is no longer valid. Please refresh the price.');

    const unavailable = await setup(draft(), 'The selected room is no longer available.');

    unavailable.fixture.componentInstance.form.patchValue(validForm());
    unavailable.fixture.componentInstance.submit();
    unavailable.fixture.detectChanges();

    expect(unavailable.fixture.nativeElement.textContent).toContain('The selected room is no longer available.');
  });

  it('keeps checkout form and summary present across desktop, tablet, and mobile widths', async () => {
    const { fixture } = await setup(draft());

    verifyResponsiveSurface(fixture, ['Guest details', 'Payment method', 'Confirm booking']);
  });
});

async function setup(initialDraft: BookingDraft | null, bookingError?: string, bookingResponse: Booking = booking()) {
  TestBed.resetTestingModule();
  const draftService = {
    draft: signal<BookingDraft | null>(initialDraft),
    clear: vi.fn(),
    removeRoomLine: vi.fn(),
  };
  const hotelService = {
    createBooking: vi.fn(() => bookingError
      ? throwError(() => new HttpErrorResponse({
        status: 409,
        statusText: 'Conflict',
        error: {
          success: false,
          message: bookingError,
          messageCode: bookingError.includes('quote') ? 'STALE_QUOTE' : 'ROOM_UNAVAILABLE',
          errors: [],
        },
      }))
      : of(bookingResponse)),
  };
  const customerApi = {
    confirmPayment: vi.fn(() => of(paymentSession())),
  };

  await TestBed.configureTestingModule({
    imports: [BookingComponent],
    providers: [
      provideRouter([]),
      { provide: BookingDraftService, useValue: draftService },
      { provide: LuxuryHotelService, useValue: hotelService },
      { provide: CustomerBookingApiService, useValue: customerApi },
    ],
  }).compileComponents();

  const router = TestBed.inject(Router);
  vi.spyOn(router, 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(BookingComponent);
  fixture.detectChanges();
  return { fixture, draftService, hotelService, customerApi, router };
}

async function settle(fixture: ComponentFixture<BookingComponent>) {
  await fixture.whenStable();
  await new Promise(resolve => setTimeout(resolve, 0));
  fixture.detectChanges();
}

function validForm() {
  return {
    firstName: 'Aarav',
    lastName: 'Sharma',
    email: 'aarav@example.com',
    phone: '+919876543210',
    termsAccepted: true,
  };
}

function draft(): BookingDraft {
  return {
    hotelId: 'hotel-1',
    hotelName: 'Sai Dwarka Ashirwad, Mumbai',
    roomTypeId: 'deluxe-room',
    roomTypeName: 'Deluxe Room',
    checkIn: '2026-06-01',
    checkOut: '2026-06-04',
    guestCount: 2,
    rooms: 1,
    basePricePerNight: 9800,
    roomImageUrl: 'room.jpg',
    location: 'Juhu Beach, Mumbai',
  };
}

function addOns() {
  return [{ id: 'spa', title: 'Spa ritual', description: 'Relaxing therapy', price: 3000 }];
}

function booking(): Booking {
  return {
    bookingId: 'SDA-100001',
    bookingReference: 'SAIDWARKAASHIRWAD-100001',
    hotelName: 'Sai Dwarka Ashirwad, Mumbai',
    roomId: 'deluxe-room',
    roomName: 'Deluxe Room',
    roomImageUrl: 'room.jpg',
    checkIn: '2026-06-01',
    checkOut: '2026-06-04',
    nights: 3,
    guests: 2,
    rooms: 1,
    guest: { firstName: 'Aarav', lastName: 'Sharma', email: 'aarav@example.com', phone: '+919876543210' },
    addOns: addOns(),
    paymentMethod: 'UPI',
    baseAmount: 29400,
    discountAmount: 2940,
    taxAmount: 5300,
    serviceFee: 900,
    totalAmount: 32660,
    status: 'Confirmed',
    createdAt: '2026-05-16',
  };
}

function bookingWithPaymentSession(session: CustomerPaymentSession): Booking {
  return {
    ...booking(),
    bookingId: 'booking-1',
    bookingReference: 'ATS-100001',
    paymentMethod: 'Online payment',
    totalAmount: session.amountDue,
    status: 'PendingPayment',
    bookingStatus: 'PendingPayment',
    paymentStatus: 'Pending',
    holdExpiresOnUtc: session.expiresOnUtc,
    paymentSession: session,
  };
}

function paymentSession(): CustomerPaymentSession {
  return {
    paymentSessionId: 'session-1',
    bookingId: 'booking-1',
    bookingNumber: 'ATS-100001',
    provider: 'RAZORPAY',
    gatewayOrderId: 'order_123',
    amountDue: 2360,
    amountInSubUnits: 236000,
    currencyCode: 'INR',
    providerName: 'Razorpay',
    status: 'Created',
    expiresOnUtc: '2026-06-01T10:15:00Z',
    checkoutOptions: {
      key: 'rzp_test_public',
      orderId: 'order_123',
      name: 'Atithi Suite',
      description: 'Booking ATS-100001',
      amountInSubUnits: 236000,
      currencyCode: 'INR',
      prefill: {
        name: 'Aarav Sharma',
        email: 'aarav@example.com',
        contact: '+919876543210',
      },
    },
  };
}

function installRazorpayMock() {
  let options!: {
    amount: number;
    currency: string;
    order_id: string;
    prefill: { email?: string | null };
    handler: (response: { razorpay_payment_id?: string; razorpay_order_id?: string; razorpay_signature?: string }) => void;
    modal: { ondismiss: () => void };
  };
  let failedHandler: (() => void) | undefined;
  const widget = {
    open: vi.fn(),
    on: vi.fn((eventName: 'payment.failed', handler: () => void) => {
      if (eventName === 'payment.failed') {
        failedHandler = handler;
      }
    }),
  };
  const Razorpay = vi.fn(function (incoming) {
    options = incoming;
    return widget;
  });
  window.Razorpay = Razorpay as unknown as Window['Razorpay'];

  return {
    Razorpay,
    widget,
    get options() {
      return options;
    },
    triggerFailed() {
      failedHandler?.();
    },
  };
}

function verifyResponsiveSurface(fixture: ComponentFixture<BookingComponent>, snippets: string[]) {
  for (const width of [1280, 768, 390]) {
    Object.defineProperty(window, 'innerWidth', { configurable: true, value: width });
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    for (const snippet of snippets) {
      expect(host.textContent).toContain(snippet);
    }

    expect(host.querySelector('button, input, select, textarea')).toBeTruthy();
    expect(host.querySelector('[class*="grid"], [class*="flex"], [class*="max-w"]')).toBeTruthy();
  }
}
