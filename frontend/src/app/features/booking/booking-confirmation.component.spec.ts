import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { Booking } from '../../core/models/customer-hotel.model';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { BookingConfirmationComponent } from './booking-confirmation.component';

describe('BookingConfirmationComponent', () => {
  it('renders a known booking confirmation', async () => {
    const { fixture } = await setup(booking());

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Your stay is reserved');
    expect(text).toContain('SAIDWARKAASHIRWAD-100001');
    expect(text).toContain('Deluxe Room');
    expect(text).toContain('Aarav Sharma');
  });

  it('renders not found state for an unknown booking', async () => {
    const { fixture } = await setup(null);

    expect(fixture.nativeElement.textContent).toContain('Booking not found');
  });

  it('prints the page when downloading an invoice', async () => {
    const { fixture } = await setup(booking());
    const print = vi.spyOn(window, 'print').mockImplementation(() => undefined);

    fixture.componentInstance.downloadInvoice();

    expect(print).toHaveBeenCalled();
    print.mockRestore();
  });
});

async function setup(response: Booking | null): Promise<{ fixture: ComponentFixture<BookingConfirmationComponent> }> {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [BookingConfirmationComponent],
    providers: [
      provideRouter([]),
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ bookingId: 'SDA-100001' }) } } },
      { provide: LuxuryHotelService, useValue: { getBooking: vi.fn(() => of(response)) } },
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
