import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { BookingDraft, BookingSummary } from '../../core/models/booking.model';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { BookingService } from '../../core/services/booking.service';
import { BookingComponent } from './booking.component';

describe('BookingComponent', () => {
  let fixture: ComponentFixture<BookingComponent>;
  let draftService: { draft: ReturnType<typeof signal<BookingDraft | null>>; clear: ReturnType<typeof vi.fn> };
  let bookingService: { create: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    draftService = {
      draft: signal<BookingDraft | null>(draft()),
      clear: vi.fn(),
    };
    bookingService = {
      create: vi.fn(() => of(confirmedBooking())),
    };

    await TestBed.configureTestingModule({
      imports: [BookingComponent],
      providers: [
        provideRouter([]),
        { provide: BookingDraftService, useValue: draftService },
        { provide: BookingService, useValue: bookingService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BookingComponent);
    fixture.detectChanges();
  });

  it('displays the selected hotel name on the booking confirmation form', () => {
    expect(fixture.nativeElement.textContent).toContain('Atithi Grand');
  });

  it('keeps the selected hotel name visible after booking is confirmed', () => {
    bookingService.create.mockReturnValueOnce(of({ ...confirmedBooking(), hotelName: '' }));

    fixture.componentInstance.submit();
    fixture.detectChanges();

    expect(draftService.clear).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Booking Confirmed!');
    expect(fixture.nativeElement.textContent).toContain('Atithi Grand');
  });
});

function draft(): BookingDraft {
  return {
    hotelId: 'hotel-1',
    hotelName: 'Atithi Grand',
    roomTypeId: 'room-type-1',
    roomTypeName: 'Deluxe Room',
    checkIn: '2026-06-01',
    checkOut: '2026-06-04',
    guestCount: 2,
    basePricePerNight: 3000,
  };
}

function confirmedBooking(): BookingSummary {
  return {
    bookingId: 'booking-1',
    bookingReference: 'BK-1001',
    hotelName: 'Atithi Grand',
    roomTypeName: 'Deluxe Room',
    checkIn: '2026-06-01',
    checkOut: '2026-06-04',
    totalNights: 3,
    baseAmount: 9000,
    gstRate: 0.12,
    gstAmount: 1080,
    totalAmount: 10080,
    status: 'Confirmed',
    createdAt: '2026-05-10T00:00:00Z',
  };
}
