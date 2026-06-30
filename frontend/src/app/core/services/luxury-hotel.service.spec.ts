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

  it('sends selected multiple-room quantity when creating a customer booking', () => {
    let createdRooms = 0;

    service.createBooking(
      {
        hotelId: 'hotel-api',
        hotelName: 'Sai Dwarka Ashirwad',
        roomTypeId: 'room-api',
        roomTypeName: 'Premier API Room',
        ratePlanId: 'rate-api',
        ratePlanName: 'Flexible',
        checkIn: '2026-06-01',
        checkOut: '2026-06-04',
        guestCount: 3,
        children: 0,
        rooms: 2,
        basePricePerNight: 9000,
        availabilityOptionId: 'option-2',
        quoteId: 'quote-2',
        totalAmount: 54000,
      },
      {
        firstName: 'Asha',
        lastName: 'Patel',
        email: 'asha@example.test',
        phone: '+919876543210',
      },
      'Pay at hotel',
      [],
      '',
      true
    ).subscribe(booking => createdRooms = booking.rooms);

    const quote = http.expectOne('/api/v1/public/bookings/quote');
    expect(quote.request.method).toBe('POST');
    expect(quote.request.body).toMatchObject({
      hotelId: 'hotel-api',
      roomTypeId: 'room-api',
      ratePlanId: 'rate-api',
      availabilityOptionId: 'option-2',
      adults: 3,
      rooms: 2,
      roomLines: [{
        roomTypeId: 'room-api',
        ratePlanId: 'rate-api',
        rooms: 2,
        adults: 3,
        availabilityOptionId: 'option-2',
      }],
    });
    quote.flush({ quoteId: 'fresh-quote-2' });

    const create = http.expectOne('/api/v1/customer/bookings');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toMatchObject({
      hotelId: 'hotel-api',
      roomTypeId: 'room-api',
      ratePlanId: 'rate-api',
      availabilityOptionId: 'option-2',
      quoteToken: 'fresh-quote-2',
      adults: 3,
      rooms: 2,
      paymentOption: 'PayAtHotel',
      termsAccepted: true,
      roomLines: [{
        lineNumber: 1,
        roomTypeId: 'room-api',
        ratePlanId: 'rate-api',
        rooms: 2,
        numberOfRooms: 2,
        adults: 3,
        children: 0,
        extraBeds: 0,
        availabilityOptionId: 'option-2',
        quoteToken: null,
      }],
    });
    create.flush({
      success: true,
      message: 'Booking confirmed',
      messageCode: 'BOOKING_CREATED',
      data: {
        bookingId: 'booking-2',
        bookingNumber: 'WEB-2002',
        hotelId: 'hotel-api',
        hotelName: 'Sai Dwarka Ashirwad',
        roomTypeId: 'room-api',
        roomTypeName: 'Premier API Room',
        checkInDate: '2026-06-01',
        checkoutDate: '2026-06-04',
        nights: 3,
        rooms: 2,
        guests: 3,
        bookingStatus: 'Confirmed',
        paymentStatus: 'Unpaid',
        currencyCode: 'INR',
        grandTotalAmount: 54000,
        paidAmount: 0,
        balanceAmount: 54000,
        refundDueAmount: 0,
        actions: [],
        roomLines: [{
          roomTypeId: 'room-api',
          roomTypeName: 'Premier API Room',
          ratePlanId: 'rate-api',
          ratePlanName: 'Flexible',
          rooms: 2,
          adults: 3,
          children: 0,
          lineTotalAmount: 54000,
        }],
        payments: [],
        documents: [],
        message: 'Reservation created successfully.',
      },
    });

    expect(createdRooms).toBe(2);
  });

  it('refreshes live availability when a selected customer room is missing a rate plan', () => {
    let createdReference = '';

    service.createBooking(
      {
        hotelId: 'sai-dwarka-ashirwad-mumbai',
        hotelName: 'Sai Dwarka Ashirwad, Mumbai',
        roomTypeId: 'premier-room',
        roomTypeName: 'Premier Room',
        checkIn: '2026-07-06',
        checkOut: '2026-07-09',
        guestCount: 2,
        children: 0,
        rooms: 1,
        basePricePerNight: 12800,
        location: 'Juhu Beach, Mumbai',
        totalAmount: 46212,
      },
      {
        firstName: 'Ram',
        lastName: 'Agre',
        email: 'ram@example.test',
        phone: '9028139490',
      },
      'Pay at hotel',
      [],
      '',
      true
    ).subscribe(booking => createdReference = booking.bookingReference);

    const hotels = http.expectOne(req =>
      req.url === '/api/v1/public/hotels' &&
      req.params.get('destination') === 'Juhu Beach, Mumbai'
    );
    hotels.flush({
      items: [hotelSummary()],
      totalCount: 1,
      page: 1,
      pageSize: 1,
    });

    const availability = http.expectOne('/api/v1/public/availability/search');
    expect(availability.request.body).toMatchObject({
      hotelId: 'hotel-api',
      checkInDate: '2026-07-06',
      checkoutDate: '2026-07-09',
      adults: 2,
      children: 0,
      rooms: 1,
      roomTypeId: null,
    });
    availability.flush({
      hotelId: 'hotel-api',
      checkInDate: '2026-07-06',
      checkoutDate: '2026-07-09',
      nights: 3,
      roomsRequested: 1,
      adults: 2,
      children: 0,
      currencyCode: 'INR',
      message: 'Available',
      options: [{
        optionId: 'option-live-premier',
        quoteId: 'quote-live-premier',
        hotelId: 'hotel-api',
        roomTypeId: 'room-api',
        roomTypeName: 'Premier API Room',
        ratePlanId: 'rate-api',
        ratePlanName: 'Flexible',
        availableRooms: 3,
        nights: 3,
        rooms: 1,
        adults: 2,
        children: 0,
        extraBeds: 0,
        currencyCode: 'INR',
        roomCharges: 38400,
        discountAmount: 0,
        taxAmount: 6912,
        grandTotalAmount: 45312,
        advanceRequiredAmount: 0,
        balanceAmount: 45312,
      }],
    });

    const quote = http.expectOne('/api/v1/public/bookings/quote');
    expect(quote.request.body).toMatchObject({
      hotelId: 'hotel-api',
      roomTypeId: 'room-api',
      ratePlanId: 'rate-api',
      availabilityOptionId: 'option-live-premier',
      adults: 2,
      rooms: 1,
      roomLines: [{
        roomTypeId: 'room-api',
        ratePlanId: 'rate-api',
        availabilityOptionId: 'option-live-premier',
        quoteToken: 'quote-live-premier',
      }],
    });
    quote.flush({ quoteId: 'fresh-live-quote' });

    const create = http.expectOne('/api/v1/customer/bookings');
    expect(create.request.body).toMatchObject({
      hotelId: 'hotel-api',
      roomTypeId: 'room-api',
      ratePlanId: 'rate-api',
      quoteToken: 'fresh-live-quote',
      roomLines: [{
        roomTypeId: 'room-api',
        ratePlanId: 'rate-api',
        availabilityOptionId: 'option-live-premier',
      }],
    });
    create.flush({
      success: true,
      message: 'Booking confirmed',
      messageCode: 'BOOKING_CREATED',
      data: {
        bookingId: 'booking-live',
        bookingNumber: 'WEB-4001',
        hotelId: 'hotel-api',
        hotelName: 'Sai Dwarka Ashirwad',
        roomTypeId: 'room-api',
        roomTypeName: 'Premier API Room',
        checkInDate: '2026-07-06',
        checkoutDate: '2026-07-09',
        nights: 3,
        rooms: 1,
        guests: 2,
        bookingStatus: 'Confirmed',
        paymentStatus: 'Unpaid',
        currencyCode: 'INR',
        grandTotalAmount: 45312,
        paidAmount: 0,
        balanceAmount: 45312,
        refundDueAmount: 0,
        actions: [],
        roomLines: [{
          roomTypeId: 'room-api',
          roomTypeName: 'Premier API Room',
          ratePlanId: 'rate-api',
          ratePlanName: 'Flexible',
          rooms: 1,
          adults: 2,
          children: 0,
          lineTotalAmount: 45312,
        }],
        payments: [],
        documents: [],
        message: 'Reservation created successfully.',
      },
    });

    expect(createdReference).toBe('WEB-4001');
  });

  it('sends mixed room types as customer booking room lines', () => {
    service.createBooking(
      {
        hotelId: 'hotel-api',
        hotelName: 'Sai Dwarka Ashirwad',
        roomTypeId: 'room-deluxe',
        roomTypeName: 'Deluxe Room + 1 more',
        checkIn: '2026-06-01',
        checkOut: '2026-06-04',
        guestCount: 5,
        children: 1,
        rooms: 2,
        basePricePerNight: 9000,
        totalAmount: 82000,
        roomLines: [
          {
            lineId: 'deluxe',
            roomTypeId: 'room-deluxe',
            roomTypeName: 'Deluxe Room',
            ratePlanId: 'rate-deluxe',
            ratePlanName: 'Flexible',
            rooms: 1,
            adults: 2,
            children: 0,
            basePricePerNight: 9000,
            totalAmount: 27000,
            availabilityOptionId: 'option-deluxe',
            quoteId: 'quote-deluxe',
          },
          {
            lineId: 'suite',
            roomTypeId: 'room-suite',
            roomTypeName: 'Suite',
            ratePlanId: 'rate-suite',
            ratePlanName: 'Breakfast',
            rooms: 1,
            adults: 2,
            children: 1,
            extraBeds: 1,
            basePricePerNight: 15000,
            totalAmount: 55000,
            availabilityOptionId: 'option-suite',
            quoteId: 'quote-suite',
          },
        ],
      },
      {
        firstName: 'Asha',
        lastName: 'Patel',
        email: 'asha@example.test',
        phone: '+919876543210',
      },
      'Pay at hotel',
      [],
      '',
      true
    ).subscribe();

    const quote = http.expectOne('/api/v1/public/bookings/quote');
    expect(quote.request.body).toMatchObject({
      hotelId: 'hotel-api',
      roomTypeId: 'room-deluxe',
      ratePlanId: 'rate-deluxe',
      availabilityOptionId: null,
      adults: 4,
      children: 1,
      rooms: 2,
      extraBeds: 1,
      roomLines: [
        {
          roomTypeId: 'room-deluxe',
          ratePlanId: 'rate-deluxe',
          rooms: 1,
          adults: 2,
          children: 0,
          availabilityOptionId: 'option-deluxe',
          quoteToken: 'quote-deluxe',
        },
        {
          roomTypeId: 'room-suite',
          ratePlanId: 'rate-suite',
          rooms: 1,
          adults: 2,
          children: 1,
          extraBeds: 1,
          availabilityOptionId: 'option-suite',
          quoteToken: 'quote-suite',
        },
      ],
    });
    quote.flush({ quoteId: 'fresh-mixed-quote' });

    const create = http.expectOne('/api/v1/customer/bookings');
    expect(create.request.body).toMatchObject({
      hotelId: 'hotel-api',
      roomTypeId: 'room-deluxe',
      ratePlanId: 'rate-deluxe',
      availabilityOptionId: null,
      quoteToken: 'fresh-mixed-quote',
      adults: 4,
      children: 1,
      rooms: 2,
      extraBeds: 1,
      roomLines: [
        {
          lineNumber: 1,
          roomTypeId: 'room-deluxe',
          ratePlanId: 'rate-deluxe',
          rooms: 1,
          adults: 2,
          children: 0,
          availabilityOptionId: 'option-deluxe',
          quoteToken: null,
        },
        {
          lineNumber: 2,
          roomTypeId: 'room-suite',
          ratePlanId: 'rate-suite',
          rooms: 1,
          adults: 2,
          children: 1,
          extraBeds: 1,
          availabilityOptionId: 'option-suite',
          quoteToken: null,
        },
      ],
    });
    create.flush({
      success: true,
      message: 'Booking confirmed',
      messageCode: 'BOOKING_CREATED',
      data: {
        bookingId: 'booking-mixed',
        bookingNumber: 'WEB-3001',
        hotelId: 'hotel-api',
        hotelName: 'Sai Dwarka Ashirwad',
        roomTypeId: 'room-deluxe',
        roomTypeName: 'Deluxe Room + 1 more',
        checkInDate: '2026-06-01',
        checkoutDate: '2026-06-04',
        nights: 3,
        rooms: 2,
        guests: 5,
        bookingStatus: 'Confirmed',
        paymentStatus: 'Unpaid',
        currencyCode: 'INR',
        grandTotalAmount: 82000,
        paidAmount: 0,
        balanceAmount: 82000,
        refundDueAmount: 0,
        actions: [],
        roomLines: [],
        payments: [],
        documents: [],
        message: 'Reservation created successfully.',
      },
    });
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
