import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { Observable, of } from 'rxjs';
import type { BookingPaymentStatus } from '../../core/models/customer-api.model';
import type { Booking } from '../../core/models/customer-hotel.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { BookingConfirmationComponent } from './booking-confirmation.component';

describe('BookingConfirmationComponent', () => {
  it('renders a known booking confirmation', async () => {
    const { fixture } = await setup(booking());

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Your stay is reserved');
    expect(text).toContain('SAIDWARKAASHIRWAD-100001');
    expect(text).toContain('Deluxe Room');
    expect(text).toContain('Rate plan: Flexible Web Rate');
    expect(text).toContain('Aarav Sharma');
  });

  it('renders not found state for an unknown booking', async () => {
    const { fixture } = await setup(null);

    expect(fixture.nativeElement.textContent).toContain('Booking not found');
  });

  it('renders missing confirmation state when no booking id is present', async () => {
    const hotelService = { getBooking: vi.fn(() => of(booking())) };
    const { fixture } = await setup(null, {}, undefined, null, hotelService);

    expect(hotelService.getBooking).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Booking not found');
  });

  it('shows backend verification while polling payment status', async () => {
    const pending = {
      ...booking(),
      status: 'PendingPayment' as const,
      bookingStatus: 'PendingPayment',
      paymentStatus: 'Pending',
    };
    const customerApi = {
      getPaymentStatus: vi.fn(() => of({
        bookingId: pending.bookingId,
        bookingStatus: 'Confirmed',
        paymentStatus: 'Paid',
        paymentSessionId: 'session-1',
        paymentSessionStatus: 'Paid',
      })),
    };

    const { fixture } = await setup(pending, { paymentSessionId: 'session-1', payment: 'verifying' }, customerApi);
    await new Promise(resolve => setTimeout(resolve, 0));
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(customerApi.getPaymentStatus).toHaveBeenCalledWith('SDA-100001');
    expect(text).toContain('Backend payment status:');
    expect(text).toContain('Paid');
  });

  it('prints the page when downloading an invoice', async () => {
    const { fixture } = await setup(booking());
    const print = vi.spyOn(window, 'print').mockImplementation(() => undefined);

    fixture.componentInstance.downloadInvoice();

    expect(print).toHaveBeenCalled();
    print.mockRestore();
  });
});

async function setup(
  response: Booking | null,
  queryParams: Record<string, string> = {},
  customerApi: { getPaymentStatus: (bookingId: string) => Observable<BookingPaymentStatus> } = {
    getPaymentStatus: vi.fn(() => of({ bookingId: '', bookingStatus: 'PendingPayment', paymentStatus: 'Pending' })),
  },
  bookingId: string | null = 'SDA-100001',
  hotelService: { getBooking: (bookingId: string) => Observable<Booking | null> } = { getBooking: vi.fn(() => of(response)) }
): Promise<{ fixture: ComponentFixture<BookingConfirmationComponent> }> {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [BookingConfirmationComponent],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: {
            paramMap: convertToParamMap(bookingId ? { bookingId } : {}),
            queryParamMap: convertToParamMap(queryParams),
          },
        },
      },
      { provide: LuxuryHotelService, useValue: hotelService },
      { provide: CustomerBookingApiService, useValue: customerApi },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(BookingConfirmationComponent);
  fixture.detectChanges();
  return { fixture };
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
    roomLines: [{
      lineId: 'deluxe-room-rp-flex',
      roomTypeId: 'deluxe-room',
      roomTypeName: 'Deluxe Room',
      ratePlanId: 'rp-flex',
      ratePlanName: 'Flexible Web Rate',
      rooms: 1,
      adults: 2,
      children: 0,
      basePricePerNight: 9800,
      totalAmount: 29400,
    }],
    guest: { firstName: 'Aarav', lastName: 'Sharma', email: 'aarav@example.com', phone: '+919876543210' },
    addOns: [],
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
