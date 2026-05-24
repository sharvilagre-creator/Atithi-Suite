import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import type { CustomerPaymentSession } from '../../core/models/customer-api.model';
import type { CustomerBookingSummary } from '../../core/models/customer-booking.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import { BookingDetailComponent } from './booking-detail.component';

describe('BookingDetailComponent', () => {
  it('creates a backend payment session when the customer retries payment', async () => {
    const createPaymentSession = vi.fn(() => of(paymentSession()));
    const { fixture, router } = await setup({
      booking: pendingBooking(),
      customerApi: { createPaymentSession },
    });
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    clickButton(fixture, 'Retry payment');
    await fixture.whenStable();
    await new Promise(resolve => setTimeout(resolve, 0));

    expect(createPaymentSession).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      paymentPurpose: 'BookingPayment',
      gatewayProviderCode: 'RAZORPAY',
    }));
    expect(navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'pending' },
    });
    expect(fixture.nativeElement.textContent).toContain('Confirmation still depends on gateway verification');
  });

  it('shows expired-hold messaging instead of retry action', async () => {
    const { fixture } = await setup({
      booking: {
        ...pendingBooking(),
        status: 'Expired',
        paymentSessionStatus: 'Expired',
        holdExpiresOnUtc: '2026-05-22T10:00:00Z',
      },
    });

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('This payment hold has expired');
    expect(text).not.toContain('Retry payment');
  });

  it('surfaces retry-session creation errors without confirming payment', async () => {
    const createPaymentSession = vi.fn(() => throwError(() => new Error('gateway unavailable')));
    const { fixture, router } = await setup({
      booking: pendingBooking(),
      customerApi: { createPaymentSession },
    });
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    clickButton(fixture, 'Retry payment');
    await fixture.whenStable();
    fixture.detectChanges();

    expect(navigate).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('We could not create a new payment session');
  });
});

async function setup(options: {
  booking: CustomerBookingSummary | null;
  customerApi?: Partial<CustomerBookingApiService>;
}): Promise<{ fixture: ComponentFixture<BookingDetailComponent>; router: Router }> {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [BookingDetailComponent],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: {
            paramMap: convertToParamMap({ bookingId: options.booking?.bookingId ?? 'missing' }),
          },
        },
      },
      {
        provide: CustomerBookingMockService,
        useValue: {
          getBooking: vi.fn(() => of(options.booking)),
          cancelBooking: vi.fn(() => of(options.booking ? { ...options.booking, status: 'Cancelled' } : null)),
        },
      },
      {
        provide: CustomerBookingApiService,
        useValue: {
          createPaymentSession: vi.fn(() => of(paymentSession())),
          ...options.customerApi,
        },
      },
    ],
  }).compileComponents();

  const router = TestBed.inject(Router);
  const fixture = TestBed.createComponent(BookingDetailComponent);
  fixture.detectChanges();
  return { fixture, router };
}

function clickButton(fixture: ComponentFixture<BookingDetailComponent>, label: string) {
  const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
  const button = buttons.find(item => item.textContent?.includes(label));
  expect(button).toBeTruthy();
  button!.click();
  fixture.detectChanges();
}

function pendingBooking(): CustomerBookingSummary {
  return {
    bookingId: 'booking-1',
    bookingReference: 'ATS-100001',
    hotelId: 'hotel-1',
    roomTypeId: 'room-1',
    hotelName: 'Atithi Grand Pune',
    roomTypeName: 'Deluxe Room',
    checkIn: '2026-06-10',
    checkOut: '2026-06-12',
    totalNights: 2,
    baseAmount: 2000,
    gstRate: 0.18,
    gstAmount: 360,
    totalAmount: 2360,
    status: 'PendingPayment',
    paymentStatus: 'Pending',
    paymentSessionStatus: 'Failed',
    holdExpiresOnUtc: '2026-06-01T10:15:00Z',
    createdAt: '2026-05-23',
    hotelImageUrl: 'hotel.jpg',
    location: 'Pune',
    guestName: 'Raj Patel',
    guestEmail: 'raj@example.com',
    guestPhone: '+919876543210',
    guests: 2,
    rooms: 1,
    paymentMethod: 'Online payment',
    cancellationPolicy: 'Free cancellation until 24 hours before arrival.',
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
  };
}
