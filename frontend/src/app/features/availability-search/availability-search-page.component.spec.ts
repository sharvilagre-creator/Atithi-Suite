import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { AvailabilitySearchPageComponent } from './availability-search-page.component';

describe('AvailabilitySearchPageComponent', () => {
  let fixture: ComponentFixture<AvailabilitySearchPageComponent>;
  let availabilitySearch: ReturnType<typeof availabilitySearchService>;
  let bookingDraft: { setFromAvailability: ReturnType<typeof vi.fn> };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    availabilitySearch = availabilitySearchService();
    bookingDraft = { setFromAvailability: vi.fn() };
    router = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [AvailabilitySearchPageComponent],
      providers: [
        { provide: AvailabilitySearchService, useValue: availabilitySearch },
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

  it('selects an option for booking handoff', () => {
    const item = response().items[0];

    fixture.componentInstance.select(item);

    expect(bookingDraft.setFromAvailability).toHaveBeenCalledWith({
      ...item.selection,
      hotelName: 'Atithi Grand',
      roomTypeName: 'Deluxe Room',
      ratePlanName: 'Best Available Rate',
    });
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office-booking-quote-price-calculation']);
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
