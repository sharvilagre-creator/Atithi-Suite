import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { BookingDraft } from '../../core/models/booking.model';
import type { Booking, BookingAddOn } from '../../core/models/customer-hotel.model';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { BookingComponent } from './booking.component';

describe('BookingComponent', () => {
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
  });

  it('toggles add-ons and confirms a booking', async () => {
    const { fixture, draftService, hotelService, router } = await setup(draft());
    const addOn = addOns()[0];

    fixture.componentInstance.toggleAddOn(addOn);
    fixture.componentInstance.form.patchValue({
      firstName: 'Aarav',
      lastName: 'Sharma',
      email: 'aarav@example.com',
      phone: '+919876543210',
      paymentMethod: 'UPI',
      promoCode: 'SUNSET10',
    });
    fixture.componentInstance.submit();

    expect(fixture.componentInstance.selectedAddOns()).toEqual([addOn]);
    expect(hotelService.createBooking).toHaveBeenCalled();
    expect(draftService.clear).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'SDA-100001']);
  });
});

async function setup(initialDraft: BookingDraft | null) {
  TestBed.resetTestingModule();
  const draftService = {
    draft: signal<BookingDraft | null>(initialDraft),
    clear: vi.fn(),
  };
  const hotelService = {
    getAddOns: vi.fn(() => of(addOns())),
    createBooking: vi.fn(() => of(booking())),
  };

  await TestBed.configureTestingModule({
    imports: [BookingComponent],
    providers: [
      provideRouter([]),
      { provide: BookingDraftService, useValue: draftService },
      { provide: LuxuryHotelService, useValue: hotelService },
    ],
  }).compileComponents();

  const router = TestBed.inject(Router);
  vi.spyOn(router, 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(BookingComponent);
  fixture.detectChanges();
  return { fixture, draftService, hotelService, router };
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

function addOns(): BookingAddOn[] {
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
