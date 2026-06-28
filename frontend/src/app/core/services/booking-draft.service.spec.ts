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

    expect(service.draft()).toMatchObject({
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
      roomLines: [expect.objectContaining({
        lineId: 'room-type-1:rate-plan-1:0',
        roomTypeId: 'room-type-1',
        roomTypeName: 'Deluxe Room',
        ratePlanId: 'rate-plan-1',
        ratePlanName: 'BAR',
        rooms: 1,
        adults: 2,
        children: 1,
        extraBeds: 0,
        basePricePerNight: 3000,
        baseRate: 9000,
        tax: 1080,
        discount: 900,
        totalAmount: 9180,
        currencyCode: 'INR',
        availabilityOptionId: 'option-1',
      })],
    });
  });

  it('adds compatible room types to the same booking draft', () => {
    service.set({
      hotelId: 'hotel-1',
      hotelName: 'Atithi Grand',
      roomTypeId: 'deluxe',
      roomTypeName: 'Deluxe Room',
      ratePlanId: 'rate-deluxe',
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guestCount: 2,
      rooms: 1,
      basePricePerNight: 3000,
      totalAmount: 9000,
    });

    service.addRoomLine({
      hotelId: 'hotel-1',
      hotelName: 'Atithi Grand',
      roomTypeId: 'suite',
      roomTypeName: 'Suite',
      ratePlanId: 'rate-suite',
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guestCount: 3,
      children: 1,
      rooms: 1,
      basePricePerNight: 5000,
      totalAmount: 15000,
    });

    const draft = service.draft();
    expect(draft?.roomTypeName).toBe('Deluxe Room + 1 more');
    expect(draft?.guestCount).toBe(5);
    expect(draft?.rooms).toBe(2);
    expect(draft?.totalAmount).toBe(24000);
    expect(draft?.roomLines?.map(line => line.roomTypeName)).toEqual(['Deluxe Room', 'Suite']);
  });
});
