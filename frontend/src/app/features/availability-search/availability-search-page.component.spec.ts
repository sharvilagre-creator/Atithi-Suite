import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BookingQuoteService } from '../../core/services/booking-quote.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { AvailabilitySearchPageComponent } from './availability-search-page.component';

describe('AvailabilitySearchPageComponent', () => {
  let fixture: ComponentFixture<AvailabilitySearchPageComponent>;
  let availabilitySearch: ReturnType<typeof availabilitySearchService>;
  let bookingQuote: ReturnType<typeof bookingQuoteService>;
  let bookingDraft: { setFromAvailability: ReturnType<typeof vi.fn>; applyQuote: ReturnType<typeof vi.fn> };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    availabilitySearch = availabilitySearchService();
    bookingQuote = bookingQuoteService();
    bookingDraft = { setFromAvailability: vi.fn(), applyQuote: vi.fn() };
    router = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [AvailabilitySearchPageComponent],
      providers: [
        { provide: AvailabilitySearchService, useValue: availabilitySearch },
        { provide: BookingQuoteService, useValue: bookingQuote },
        { provide: RateInventoryService, useValue: rateInventoryService() },
        { provide: BookingDraftService, useValue: bookingDraft },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AvailabilitySearchPageComponent);
    fixture.detectChanges();
  });

  it('renders required form fields and result grid columns', () => {
    fixture.componentInstance.response = response();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Availability & Quote');
    expect(text).toContain('Hotel');
    expect(text).toContain('Check-in Date');
    expect(text).toContain('Checkout Date');
    expect(text).toContain('Adults');
    expect(text).toContain('Children');
    expect(text).toContain('Rooms');
    expect(text).toContain('Room Type');
    expect(text).toContain('Rate Plan');
    expect(text).toContain('Promo Code');
    expect(text).toContain('Available Rooms');
    expect(text).toContain('Base Rate');
    expect(text).toContain('Tax');
    expect(text).toContain('Discount');
    expect(text).toContain('Total Amount');
    expect(text).toContain('Cancellation Policy');
  });

  it('defaults optional room and rate filters to all options', () => {
    const selects = fixture.nativeElement.querySelectorAll('select') as NodeListOf<HTMLSelectElement>;
    const roomTypeSelect = Array.from(selects).find(select => select.name === 'roomTypeId');
    const ratePlanSelect = Array.from(selects).find(select => select.name === 'ratePlanId');

    expect(fixture.componentInstance.request.roomTypeId).toBeNull();
    expect(fixture.componentInstance.request.ratePlanId).toBeNull();
    expect(roomTypeSelect?.selectedOptions[0]?.textContent).toContain('All Room Types');
    expect(ratePlanSelect?.selectedOptions[0]?.textContent).toContain('All Rate Plans');
  });

  it('shows local validation errors before calling the API', () => {
    fixture.componentInstance.request.hotelId = '';

    fixture.componentInstance.search();
    fixture.detectChanges();

    expect(availabilitySearch.search).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Hotel is required.');
  });

  it('submits valid search requests and renders backend results', () => {
    fixture.componentInstance.request = {
      hotelId: 'hotel-1',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      children: 0,
      rooms: 1,
      roomTypeId: null,
      ratePlanId: null,
      promoCode: 'SUMMER10',
    };

    fixture.componentInstance.search();
    fixture.detectChanges();

    expect(availabilitySearch.search).toHaveBeenCalledWith(fixture.componentInstance.request);
    expect(fixture.nativeElement.textContent).toContain('Deluxe Room');
    expect(fixture.nativeElement.textContent).toContain('Best Available Rate');
    expect(fixture.nativeElement.textContent).toContain('Flexible');
  });

  it('displays backend validation errors', () => {
    availabilitySearch.search.mockReturnValueOnce(throwError(() => ({
      error: { errors: { checkoutDate: ['Checkout date must be after check-in date.'] } },
    })));
    fixture.componentInstance.request = {
      hotelId: 'hotel-1',
      checkInDate: '2026-06-04',
      checkoutDate: '2026-06-05',
      adults: 2,
      children: 0,
      rooms: 1,
    };

    fixture.componentInstance.search();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Checkout date must be after check-in date.');
  });

  it('selects an option and calculates the quote inline', () => {
    const item = response().items[0];

    fixture.componentInstance.select(item);
    fixture.detectChanges();

    expect(bookingDraft.setFromAvailability).toHaveBeenCalledWith({
      ...item.selection,
      hotelName: 'Atithi Grand',
      roomTypeName: 'Deluxe Room',
      ratePlanName: 'Best Available Rate',
    });
    expect(bookingQuote.quote).toHaveBeenCalledWith({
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
      availabilityOptionId: 'option-1',
    });
    expect(bookingDraft.applyQuote).toHaveBeenCalledWith(quoteResponse());
    expect(router.navigate).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Grand Total');
    expect(fixture.nativeElement.textContent).toContain('Continue To');
    expect(fixture.nativeElement.textContent).toContain('New Reservation');
    expect(fixture.nativeElement.textContent).toContain('Walk-in Booking');
  });

  it('continues from an inline quote to new reservation', () => {
    fixture.componentInstance.quote = quoteResponse();

    fixture.componentInstance.continueToBooking();

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings/new']);
  });

  it('continues from an inline quote to walk-in booking with selected stay context', () => {
    const item = response().items[0];
    fixture.componentInstance.selectedOption = item;
    fixture.componentInstance.quote = quoteResponse();
    fixture.componentInstance.quoteExtraBeds = 2;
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
          route: '/admin/availability-search',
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

function availabilitySearchService() {
  return {
    search: vi.fn(() => of(response())),
  };
}

function bookingQuoteService() {
  return {
    quote: vi.fn(() => of(quoteResponse())),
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

function response() {
  return {
    hotelId: 'hotel-1',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    nights: 3,
    roomsRequested: 1,
    adults: 2,
    children: 0,
    currencyCode: 'INR',
    promo: { code: 'SUMMER10', applied: true, discountAmount: 900, message: 'Promo code applied.' },
    message: '1 available option found.',
    items: [
      {
        optionId: 'option-1',
        hotelId: 'hotel-1',
        roomTypeId: 'room-type-1',
        roomTypeName: 'Deluxe Room',
        ratePlanId: 'rate-plan-1',
        ratePlanName: 'Best Available Rate',
        availableRooms: 4,
        baseRate: 9000,
        tax: 1080,
        discount: 900,
        totalAmount: 9180,
        currencyCode: 'INR',
        cancellationPolicy: { id: 1, name: 'Flexible', summary: 'Free cancellation before configured cutoff.', refundAllowed: true },
        promo: { code: 'SUMMER10', applied: true, discountAmount: 900, message: 'Promo code applied.' },
        nightlyBreakdown: [],
        selection: {
          optionId: 'option-1',
          hotelId: 'hotel-1',
          roomTypeId: 'room-type-1',
          ratePlanId: 'rate-plan-1',
          checkInDate: '2026-06-01',
          checkoutDate: '2026-06-04',
          adults: 2,
          children: 0,
          rooms: 1,
          baseRate: 9000,
          tax: 1080,
          discount: 900,
          totalAmount: 9180,
          currencyCode: 'INR',
          promoCode: 'SUMMER10',
        },
      },
    ],
  };
}
