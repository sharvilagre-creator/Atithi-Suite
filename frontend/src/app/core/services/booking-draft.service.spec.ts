import { TestBed } from '@angular/core/testing';
import { BookingDraftService } from './booking-draft.service';

describe('BookingDraftService', () => {
  let service: BookingDraftService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(BookingDraftService);
  });

  it('stores selected availability option as a booking draft', () => {
    service.setFromAvailability({
      optionId: 'option-1',
      hotelId: 'hotel-1',
      hotelName: 'Atithi Grand',
      roomTypeId: 'room-type-1',
      roomTypeName: 'Deluxe Room',
      ratePlanId: 'rate-plan-1',
      ratePlanName: 'BAR',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
      adults: 2,
      children: 1,
      rooms: 1,
      baseRate: 9000,
      tax: 1080,
      discount: 900,
      totalAmount: 9180,
      currencyCode: 'INR',
      promoCode: 'SUMMER10',
    });

    expect(service.draft()).toEqual({
      hotelId: 'hotel-1',
      hotelName: 'Atithi Grand',
      roomTypeId: 'room-type-1',
      roomTypeName: 'Deluxe Room',
      ratePlanId: 'rate-plan-1',
      ratePlanName: 'BAR',
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guestCount: 3,
      basePricePerNight: 3000,
      rooms: 1,
      children: 1,
      baseRate: 9000,
      tax: 1080,
      discount: 900,
      totalAmount: 9180,
      currencyCode: 'INR',
      promoCode: 'SUMMER10',
      availabilityOptionId: 'option-1',
    });
  });
});
