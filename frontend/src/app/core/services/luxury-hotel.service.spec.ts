import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import type { Room } from '../models/customer-hotel.model';
import { LuxuryHotelService } from './luxury-hotel.service';

describe('LuxuryHotelService', () => {
  let service: LuxuryHotelService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(LuxuryHotelService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches available rooms through the customer availability API', () => {
    const query = {
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: '',
    };
    let result = serviceResult();

    service.searchRooms(query).subscribe(items => result = items);

    const hotels = http.expectOne(req =>
      req.url === '/api/v1/public/hotels' &&
      req.params.get('destination') === 'Mumbai' &&
      req.params.get('checkInDate') === '2026-06-01'
    );
    hotels.flush({
      items: [hotelSummary()],
      totalCount: 1,
      page: 1,
      pageSize: 1,
    });

    const availability = http.expectOne('/api/v1/public/availability/search');
    expect(availability.request.method).toBe('POST');
    expect(availability.request.body).toMatchObject({
      hotelId: 'hotel-api',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-03',
      adults: 2,
      rooms: 1,
    });
    availability.flush({
      hotelId: 'hotel-api',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-03',
      nights: 2,
      roomsRequested: 1,
      adults: 2,
      children: 0,
      currencyCode: 'INR',
      message: 'Available',
      options: [{
        optionId: 'option-1',
        quoteId: 'quote-1',
        hotelId: 'hotel-api',
        roomTypeId: 'room-api',
        roomTypeName: 'Premier API Room',
        ratePlanId: 'rate-api',
        ratePlanName: 'Flexible',
        availableRooms: 3,
        nights: 2,
        rooms: 1,
        adults: 2,
        children: 0,
        extraBeds: 0,
        currencyCode: 'INR',
        roomCharges: 18000,
        discountAmount: 1000,
        taxAmount: 3060,
        grandTotalAmount: 20060,
        advanceRequiredAmount: 5000,
        balanceAmount: 15060,
        cancellationPolicy: {
          policyName: 'Flexible',
          summary: 'Free cancellation before 24 hours.',
          refundAllowed: true,
          freeCancellationBeforeHours: 24,
          chargeType: 'Percentage',
          chargeValue: 0,
        },
      }],
    });

    const detail = http.expectOne('/api/v1/public/hotels/hotel-api');
    detail.flush(hotelDetail());

    expect(result[0].name).toBe('Premier API Room');
    expect(result[0].basePricePerNight).toBe(9000);
    expect(result[0].availabilityOptionId).toBe('option-1');
    expect(result[0].quoteId).toBe('quote-1');

    const draft = service.createDraft(result[0], query);
    expect(draft.hotelId).toBe('hotel-api');
    expect(draft.ratePlanId).toBe('rate-api');
    expect(draft.availabilityOptionId).toBe('option-1');
    expect(draft.quoteId).toBe('quote-1');
    expect(draft.totalAmount).toBe(20060);
  });

  it('uses the public website hotel id when hotel discovery is unavailable locally', () => {
    let rooms = serviceResult();

    service.searchRooms({
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: '',
    }).subscribe(items => rooms = items);

    const hotels = http.expectOne(req => req.url === '/api/v1/public/hotels');
    hotels.flush({ items: [], totalCount: 0, page: 1, pageSize: 1 });

    const availability = http.expectOne('/api/v1/public/availability/search');
    expect(availability.request.body.hotelId).toBe('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb');
    availability.flush({
      hotelId: 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-03',
      nights: 2,
      roomsRequested: 1,
      adults: 2,
      children: 0,
      currencyCode: 'INR',
      message: 'Available',
      options: [{
        optionId: 'seed-option',
        quoteId: 'seed-quote',
        hotelId: 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
        roomTypeId: 'seed-deluxe',
        roomTypeName: 'Deluxe Room',
        ratePlanId: 'seed-rate',
        ratePlanName: 'Flexible Web Rate',
        availableRooms: 4,
        nights: 2,
        rooms: 1,
        adults: 2,
        children: 0,
        extraBeds: 0,
        currencyCode: 'INR',
        roomCharges: 19600,
        discountAmount: 0,
        taxAmount: 0,
        grandTotalAmount: 19600,
        advanceRequiredAmount: 0,
        balanceAmount: 19600,
      }],
    });

    const detail = http.expectOne('/api/v1/public/hotels/bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb');
    detail.flush({}, { status: 500, statusText: 'Server Error' });

    expect(rooms[0].name).toBe('Deluxe Room');
    expect(rooms[0].ratePlanName).toBe('Flexible Web Rate');
    expect(rooms[0].totalAmount).toBe(19600);
  });

  it('returns an empty state for unsupported destinations', () => {
    let rooms = serviceResult();

    service.searchRooms({
      destination: 'Delhi',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: '',
    }).subscribe(items => rooms = items);

    const hotels = http.expectOne(req => req.url === '/api/v1/public/hotels');
    hotels.flush({ items: [], totalCount: 0, page: 1, pageSize: 1 });

    expect(rooms).toHaveLength(0);
  });

  it('calculates discounts, add-ons, taxes, and service fee for a draft', () => {
    const draft = service.createDraft({
      roomTypeId: 'deluxe-room',
      hotelId: 'sun-n-sand-mumbai',
      slug: 'deluxe-room',
      name: 'Deluxe Room',
      description: 'Room',
      maxGuests: 2,
      basePricePerNight: 10000,
      imageUrls: ['room.jpg'],
      isActive: true,
      sizeSqFt: 260,
      bedType: 'King',
      availableRooms: 2,
      features: [],
      refundable: true,
      breakfastIncluded: false,
      longDescription: 'Long room',
      capacityLabel: 'Up to 2 guests',
      policies: ['Policy'],
      gallery: ['room.jpg'],
    }, {
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guests: 2,
      rooms: 1,
      promoCode: 'SUNSET10',
    });

    const price = service.calculatePrice(draft, [{ id: 'spa', title: 'Spa', description: 'Spa', price: 3000 }], 'SUNSET10');

    expect(price.nights).toBe(3);
    expect(price.baseAmount).toBe(30000);
    expect(price.discountAmount).toBe(3000);
    expect(price.addOnsTotal).toBe(3000);
    expect(price.serviceFee).toBe(900);
    expect(price.totalAmount).toBeGreaterThan(price.baseAmount);
  });
});

function serviceResult() {
  return [] as Room[];
}

function hotelSummary() {
  return {
    hotelId: 'hotel-api',
    hotelName: 'Sai Dwarka Ashirwad',
    city: 'Mumbai',
    state: 'Maharashtra',
    country: 'India',
    currencyCode: 'INR',
    lowestPricePerNight: 9000,
    imageUrls: ['hotel.jpg'],
    amenities: ['Wi-Fi'],
    payAtHotelAvailable: true,
    onlinePaymentAvailable: true,
  };
}

function hotelDetail() {
  return {
    ...hotelSummary(),
    address: null,
    checkInTime: '14:00',
    checkOutTime: '11:00',
    policies: ['Government ID required.'],
    roomTypes: [{
      roomTypeId: 'room-api',
      hotelId: 'hotel-api',
      roomTypeName: 'Premier API Room',
      description: 'API-backed room for availability results.',
      baseOccupancy: 2,
      maxOccupancy: 3,
      maxAdults: 3,
      maxChildren: 1,
      baseRate: 9500,
      availableRooms: 3,
      imageUrls: ['room.jpg'],
      amenities: ['Breakfast included', 'Wi-Fi'],
      ratePlans: [{
        ratePlanId: 'rate-api',
        ratePlanName: 'Flexible',
        isRefundable: true,
        payAtHotelAllowed: true,
        onlinePaymentRequired: false,
        cancellationPolicy: {
          policyName: 'Flexible',
          summary: 'Free cancellation before 24 hours.',
          refundAllowed: true,
          freeCancellationBeforeHours: 24,
          chargeType: 'Percentage',
          chargeValue: 0,
        },
      }],
    }],
  };
}
