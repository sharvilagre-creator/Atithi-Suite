import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { BookingDraft, BookingDraftRoomLine } from '../../core/models/booking.model';
import type { Booking, BookingSearchQuery, Guest, Room } from '../../core/models/customer-hotel.model';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { BookingSearchPageComponent } from '../booking-search/booking-search-page.component';
import { BookingComponent } from './booking.component';
import { BookingConfirmationComponent } from './booking-confirmation.component';

describe('Customer website mixed-room booking flow', () => {
  it('searches live rooms, selects mixed room types, confirms checkout, and renders confirmation', async () => {
    const query = searchQuery();
    const rooms = [
      liveRoom('deluxe-room', 'Deluxe Room', 'Flexible Web Rate', 9800),
      liveRoom('premier-room', 'Premier Room', 'Breakfast Saver', 12800),
    ];
    const booking = confirmedBooking(rooms);
    const hotelService = {
      getDefaultSearch: vi.fn(() => query),
      searchRooms: vi.fn(() => of(rooms)),
      createDraft: vi.fn((room: Room, search: Partial<BookingSearchQuery>) => draftForRoom(room, search)),
      createBooking: vi.fn((draft: BookingDraft, guest: Guest, paymentMethod: string) => of({
        ...booking,
        guest,
        paymentMethod,
        roomLines: draft.roomLines ?? booking.roomLines,
      })),
      getBooking: vi.fn(() => of(booking)),
    };
    const customerApi = {
      confirmPayment: vi.fn(),
      getPaymentStatus: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [BookingSearchPageComponent, BookingComponent, BookingConfirmationComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            queryParamMap: of(convertToParamMap(query)),
            snapshot: {
              paramMap: convertToParamMap({ bookingId: booking.bookingId }),
              queryParamMap: convertToParamMap({}),
            },
          },
        },
        BookingDraftService,
        { provide: LuxuryHotelService, useValue: hotelService },
        { provide: CustomerBookingApiService, useValue: customerApi },
      ],
    }).compileComponents();

    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const draftService = TestBed.inject(BookingDraftService);

    const searchFixture = TestBed.createComponent(BookingSearchPageComponent);
    searchFixture.detectChanges();
    expect(searchFixture.nativeElement.textContent).toContain('Deluxe Room');
    expect(searchFixture.nativeElement.textContent).toContain('Premier Room');

    searchFixture.componentInstance.bookRoom(rooms[0]);
    searchFixture.componentInstance.bookRoom(rooms[1]);

    const selectedDraft = draftService.draft();
    expect(selectedDraft?.roomLines?.map(line => line.roomTypeName)).toEqual(['Deluxe Room', 'Premier Room']);
    expect(selectedDraft?.roomLines?.map(line => line.ratePlanName)).toEqual(['Flexible Web Rate', 'Breakfast Saver']);

    const checkoutFixture = TestBed.createComponent(BookingComponent);
    checkoutFixture.detectChanges();
    expect(checkoutFixture.nativeElement.textContent).toContain('Rate plan: Flexible Web Rate');
    expect(checkoutFixture.nativeElement.textContent).toContain('Rate plan: Breakfast Saver');

    checkoutFixture.componentInstance.form.patchValue({
      firstName: 'Aarav',
      lastName: 'Sharma',
      email: 'aarav@example.com',
      phone: '+919876543210',
      paymentMethod: 'Pay at hotel',
      termsAccepted: true,
    });
    checkoutFixture.componentInstance.submit();
    await settle(checkoutFixture);

    expect(hotelService.createBooking).toHaveBeenCalledWith(
      expect.objectContaining({
        roomLines: expect.arrayContaining([
          expect.objectContaining({ roomTypeId: 'deluxe-room', ratePlanId: 'rate-deluxe-room' }),
          expect.objectContaining({ roomTypeId: 'premier-room', ratePlanId: 'rate-premier-room' }),
        ]),
      }),
      expect.objectContaining({ email: 'aarav@example.com' }),
      'Pay at hotel',
      [],
      '',
      true
    );
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/confirmation', booking.bookingId]);

    const confirmationFixture = TestBed.createComponent(BookingConfirmationComponent);
    confirmationFixture.detectChanges();
    expect(confirmationFixture.nativeElement.textContent).toContain('Your stay is reserved');
    expect(confirmationFixture.nativeElement.textContent).toContain('Deluxe Room x 1');
    expect(confirmationFixture.nativeElement.textContent).toContain('Premier Room x 1');
    expect(confirmationFixture.nativeElement.textContent).toContain('Rate plan: Breakfast Saver');
  });
});

async function settle(fixture: ComponentFixture<BookingComponent>) {
  await fixture.whenStable();
  await new Promise(resolve => setTimeout(resolve, 0));
  fixture.detectChanges();
}

function searchQuery(): BookingSearchQuery {
  return {
    destination: 'Mumbai',
    checkIn: '2026-07-06',
    checkOut: '2026-07-09',
    guests: 2,
    rooms: 1,
    promoCode: '',
  };
}

function liveRoom(roomTypeId: string, name: string, ratePlanName: string, basePricePerNight: number): Room {
  const ratePlanId = `rate-${roomTypeId}`;
  return {
    roomTypeId,
    hotelId: 'hotel-1',
    slug: roomTypeId,
    name,
    description: `${name} description`,
    maxGuests: 2,
    basePricePerNight,
    imageUrls: [`${roomTypeId}.jpg`],
    isActive: true,
    ratePlanId,
    ratePlanName,
    availabilityOptionId: `option-${roomTypeId}`,
    quoteId: `quote-${roomTypeId}`,
    roomCharges: basePricePerNight * 3,
    tax: Math.round(basePricePerNight * 3 * 0.18),
    totalAmount: Math.round(basePricePerNight * 3 * 1.18),
    currencyCode: 'INR',
    sizeSqFt: 320,
    bedType: 'King',
    availableRooms: 3,
    features: ['Rain shower'],
    refundable: true,
    breakfastIncluded: ratePlanName.includes('Breakfast'),
    longDescription: `${name} long description`,
    capacityLabel: 'Up to 2 guests',
    policies: ['Free cancellation before 24 hours.'],
    gallery: [`${roomTypeId}.jpg`],
  };
}

function draftForRoom(room: Room, search: Partial<BookingSearchQuery>): BookingDraft {
  const line: BookingDraftRoomLine = {
    lineId: `${room.roomTypeId}:${room.ratePlanId}:0`,
    roomTypeId: room.roomTypeId,
    roomTypeName: room.name,
    ratePlanId: room.ratePlanId,
    ratePlanName: room.ratePlanName,
    rooms: Math.max(1, Number(search.rooms || 1)),
    adults: Math.max(1, Number(search.guests || 1)),
    children: 0,
    basePricePerNight: room.basePricePerNight,
    roomCharges: room.roomCharges,
    tax: room.tax,
    totalAmount: room.totalAmount,
    currencyCode: room.currencyCode,
    availabilityOptionId: room.availabilityOptionId,
    quoteId: room.quoteId,
    roomImageUrl: room.imageUrls[0],
  };
  return {
    hotelId: room.hotelId,
    hotelName: 'Sai Dwarka Ashirwad, Mumbai',
    roomTypeId: room.roomTypeId,
    roomTypeName: room.name,
    ratePlanId: room.ratePlanId,
    ratePlanName: room.ratePlanName,
    checkIn: search.checkIn ?? '2026-07-06',
    checkOut: search.checkOut ?? '2026-07-09',
    guestCount: Math.max(1, Number(search.guests || 1)),
    rooms: line.rooms,
    basePricePerNight: room.basePricePerNight,
    roomCharges: room.roomCharges,
    tax: room.tax,
    totalAmount: room.totalAmount,
    currencyCode: room.currencyCode,
    availabilityOptionId: room.availabilityOptionId,
    quoteId: room.quoteId,
    roomImageUrl: room.imageUrls[0],
    location: 'Juhu Beach, Mumbai',
    promoCode: search.promoCode ?? '',
    roomLines: [line],
  };
}

function confirmedBooking(rooms: Room[]): Booking {
  const roomLines = rooms.map((room): BookingDraftRoomLine => ({
    lineId: `${room.roomTypeId}:${room.ratePlanId}:0`,
    roomTypeId: room.roomTypeId,
    roomTypeName: room.name,
    ratePlanId: room.ratePlanId,
    ratePlanName: room.ratePlanName,
    rooms: 1,
    adults: 2,
    children: 0,
    basePricePerNight: room.basePricePerNight,
    totalAmount: room.totalAmount,
  }));
  const baseAmount = roomLines.reduce((sum, line) => sum + line.basePricePerNight * 3, 0);
  const taxAmount = Math.round(baseAmount * 0.18);
  return {
    bookingId: 'SDA-200001',
    bookingReference: 'SAIDWARKAASHIRWAD-200001',
    hotelName: 'Sai Dwarka Ashirwad, Mumbai',
    roomId: roomLines[0].roomTypeId,
    roomName: `${roomLines[0].roomTypeName} + 1 more`,
    roomImageUrl: 'deluxe-room.jpg',
    checkIn: '2026-07-06',
    checkOut: '2026-07-09',
    nights: 3,
    guests: 4,
    rooms: 2,
    roomLines,
    guest: { firstName: 'Aarav', lastName: 'Sharma', email: 'aarav@example.com', phone: '+919876543210' },
    addOns: [],
    paymentMethod: 'Pay at hotel',
    baseAmount,
    discountAmount: 0,
    taxAmount,
    serviceFee: 900,
    totalAmount: baseAmount + taxAmount + 900,
    status: 'Confirmed',
    createdAt: '2026-06-30',
  };
}
