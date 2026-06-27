import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { BookingQuoteService } from '../../core/services/booking-quote.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { BookingQuotePageComponent } from './booking-quote-page.component';

describe('BookingQuotePageComponent', () => {
  let fixture: ComponentFixture<BookingQuotePageComponent>;
  let bookingQuote: ReturnType<typeof bookingQuoteService>;
  let bookingDraft: {
    draft: ReturnType<typeof vi.fn>;
    set: ReturnType<typeof vi.fn>;
    applyQuote: ReturnType<typeof vi.fn>;
  };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    bookingQuote = bookingQuoteService();
    bookingDraft = { draft: vi.fn(() => null), set: vi.fn(), applyQuote: vi.fn() };
    router = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [BookingQuotePageComponent],
      providers: [
        { provide: BookingQuoteService, useValue: bookingQuote },
        { provide: RateInventoryService, useValue: rateInventoryService() },
        { provide: BookingDraftService, useValue: bookingDraft },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BookingQuotePageComponent);
    fixture.detectChanges();
  });

  it('calculates a manual quote, stores a booking draft, and shows booking destinations', () => {
    fixture.componentInstance.request = quoteRequest();

    fixture.componentInstance.calculate();
    fixture.detectChanges();

    expect(bookingQuote.quote).toHaveBeenCalledWith(quoteRequest());
    expect(bookingDraft.set).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'hotel-1',
      hotelName: 'Atithi Grand',
      roomTypeId: 'room-type-1',
      roomTypeName: 'Deluxe Room',
      ratePlanId: 'rate-plan-1',
      ratePlanName: 'Best Available Rate',
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guestCount: 2,
      basePricePerNight: 3000,
      quoteId: 'quote-1',
      totalAmount: 9072,
    }));
    expect(bookingDraft.applyQuote).toHaveBeenCalledWith(quoteResponse());
    expect(fixture.nativeElement.textContent).toContain('Grand Total');
    expect(fixture.nativeElement.textContent).toContain('Continue To');
    expect(fixture.nativeElement.textContent).toContain('New Reservation');
    expect(fixture.nativeElement.textContent).toContain('Walk-in Booking');
  });

  it('shows the compact quote header stats from the current request', () => {
    fixture.componentInstance.request = { ...quoteRequest(), adults: 2, children: 1, rooms: 2 };

    fixture.detectChanges();

    expect(fixture.componentInstance.stayNights()).toBe(3);
    expect(fixture.componentInstance.guestCount()).toBe(3);
    expect(fixture.nativeElement.textContent).toContain('Booking Quote');
    expect(fixture.nativeElement.textContent).toContain('Nights');
    expect(fixture.nativeElement.textContent).toContain('Rooms');
    expect(fixture.nativeElement.textContent).toContain('Guests');
  });

  it('continues from a manual quote to new reservation by default', () => {
    fixture.componentInstance.quote = quoteResponse();

    fixture.componentInstance.continueToBooking();

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings/new']);
  });

  it('continues from a manual quote to walk-in booking with quote context', () => {
    fixture.componentInstance.request = { ...quoteRequest(), extraBeds: 2 };
    fixture.componentInstance.quote = { ...quoteResponse(), extraBeds: 2 };
    fixture.componentInstance.redirectTarget = 'walkIn';

    fixture.componentInstance.continueToBooking();

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/walk-in'], {
      queryParams: {
        hotelId: 'hotel-1',
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        checkInDate: '2026-06-01',
        checkoutDate: '2026-06-04',
        adults: 2,
        children: 0,
        extraBedCount: 2,
      },
      state: {
        walkInReturnTarget: {
          route: '/admin/front-office-booking-quote-price-calculation',
        },
      },
    });
  });
});

function rateInventoryService() {
  return {
    listHotels: vi.fn(() => of([{ id: 'hotel-1', code: 'HTL', name: 'Atithi Grand', status: 'Active' }])),
    listRoomTypeLookups: vi.fn(() => of([{ id: 'room-type-1', code: 'DLX', name: 'Deluxe Room', status: 'Active', parentId: 'hotel-1' }])),
    listRatePlanLookups: vi.fn(() => of([{ id: 'rate-plan-1', code: 'BAR', name: 'Best Available Rate', status: 'Active', parentId: 'hotel-1' }])),
  };
}

function bookingQuoteService() {
  return {
    quote: vi.fn(() => of(quoteResponse())),
  };
}

function quoteRequest() {
  return {
    hotelId: 'hotel-1',
    roomTypeId: 'room-type-1',
    ratePlanId: 'rate-plan-1',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    adults: 2,
    children: 0,
    rooms: 1,
    extraBeds: 0,
    promoCode: 'SUMMER10',
    availabilityOptionId: null,
  };
}

function quoteResponse() {
  return {
    quoteId: 'quote-1',
    hotelId: 'hotel-1',
    roomTypeId: 'room-type-1',
    ratePlanId: 'rate-plan-1',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    nights: 3,
    rooms: 1,
    adults: 2,
    children: 0,
    extraBeds: 0,
    currencyCode: 'INR',
    roomCharges: 9000,
    extraAdultAmount: 0,
    extraChildAmount: 0,
    extraBedAmount: 0,
    discountAmount: 900,
    taxAmount: 972,
    grandTotalAmount: 9072,
    advanceRequiredAmount: 2000,
    balanceAmount: 7072,
    promo: { code: 'SUMMER10', applied: true, discountAmount: 900, message: 'Promo code applied.' },
    cancellationPolicy: { id: 1, name: 'Flexible', summary: 'Free cancellation before configured cutoff.', refundAllowed: true, freeCancellationBeforeHours: 24, chargeType: 'None', chargeValue: 0 },
    noShowPolicy: { id: 2, name: 'No-show', summary: 'No-show charge applies.', refundAllowed: false, freeCancellationBeforeHours: 0, chargeType: 'Percentage', chargeValue: 100 },
    nightlyBreakdown: [
      {
        date: '2026-06-01',
        baseRate: 3000,
        rooms: 1,
        roomCharge: 3000,
        extraAdults: 0,
        extraAdultRate: 0,
        extraAdultAmount: 0,
        extraChildren: 0,
        extraChildRate: 0,
        extraChildAmount: 0,
        extraBeds: 0,
        extraBedRate: 0,
        extraBedAmount: 0,
        discountAmount: 300,
        taxProfileId: 1,
        taxAmount: 324,
        totalAmount: 3024,
      },
    ],
    roomLines: [],
    message: 'Quote calculated successfully.',
  };
}
