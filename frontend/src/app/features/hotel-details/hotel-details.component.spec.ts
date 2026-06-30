import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { BookingDraft } from '../../core/models/booking.model';
import type { CustomerAvailabilitySearchRequest, PublicHotelDetail } from '../../core/models/customer-api.model';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { HotelDetailsComponent } from './hotel-details.component';

describe('HotelDetailsComponent', () => {
  let fixture: ComponentFixture<HotelDetailsComponent>;
  let customerApi: { getHotel: ReturnType<typeof vi.fn>; searchAvailability: ReturnType<typeof vi.fn> };
  let hotelService: { createDraft: ReturnType<typeof vi.fn> };
  let draftService: { addRoomLine: ReturnType<typeof vi.fn> };
  let router: Router;
  let title: { setTitle: ReturnType<typeof vi.fn> };
  let meta: { updateTag: ReturnType<typeof vi.fn>; removeTag: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    const createdDraft = bookingDraft();
    customerApi = {
      getHotel: vi.fn(() => of(hotelMock())),
      searchAvailability: vi.fn((request: CustomerAvailabilitySearchRequest) => of(availabilityMock(request))),
    };
    hotelService = {
      createDraft: vi.fn(() => createdDraft),
    };
    draftService = { addRoomLine: vi.fn() };
    title = { setTitle: vi.fn() };
    meta = { updateTag: vi.fn(), removeTag: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [HotelDetailsComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ id: 'atithi-bayfront-mumbai--h-mumbai-bay' }),
              queryParamMap: convertToParamMap({ checkIn: '2026-06-02', checkOut: '2026-06-05' }),
            },
          },
        },
        { provide: CustomerBookingApiService, useValue: customerApi },
        { provide: LuxuryHotelService, useValue: hotelService },
        { provide: BookingDraftService, useValue: draftService },
        { provide: Title, useValue: title },
        { provide: Meta, useValue: meta },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(HotelDetailsComponent);
    fixture.detectChanges();
  });

  it('loads English slug routes while applying localized hotel SEO metadata', () => {
    expect(customerApi.getHotel).toHaveBeenCalledWith('h-mumbai-bay');
    expect(customerApi.searchAvailability).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'h-mumbai-bay',
      checkInDate: '2026-06-02',
      checkoutDate: '2026-06-05',
    }));
    expect(fixture.nativeElement.textContent).toContain('Localized Atithi Bayfront');
    expect(title.setTitle).toHaveBeenCalledWith('Localized Hotel SEO');
    expect(meta.updateTag).toHaveBeenCalledWith({ name: 'description', content: 'Localized hotel description.' });
    expect(meta.updateTag).toHaveBeenCalledWith({ property: 'og:url', content: 'http://localhost:4200/hotels/atithi-bayfront-mumbai--h-mumbai-bay' });
  });

  it('stores localized content for booking without replacing the stable hotel id', () => {
    const room = fixture.componentInstance.hotel()!.roomTypes[0];
    fixture.componentInstance.bookRoom(room);

    expect(hotelService.createDraft).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'h-mumbai-bay',
      roomTypeId: 'r-mum-deluxe',
      name: 'Localized Deluxe Room',
      quoteId: 'quote-deluxe',
    }), expect.objectContaining({
      checkIn: '2026-06-02',
      checkOut: '2026-06-05',
      guests: 2,
    }));
    expect(draftService.addRoomLine).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'h-mumbai-bay',
      hotelName: 'Localized Atithi Bayfront',
      roomTypeId: 'r-mum-deluxe',
      roomTypeName: 'Localized Deluxe Room',
    }));
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/new']);
  });

  it('routes room selections without live availability back through search', () => {
    const room = {
      ...fixture.componentInstance.hotel()!.roomTypes[0],
      ratePlanId: undefined,
      availabilityOptionId: undefined,
      quoteId: undefined,
    };
    fixture.componentInstance.bookRoom(room);

    expect(draftService.addRoomLine).not.toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/booking-search'], {
      queryParams: expect.objectContaining({ checkIn: '2026-06-02', checkOut: '2026-06-05' }),
    });
  });
});

function hotelMock(): PublicHotelDetail {
  return {
    hotelId: 'h-mumbai-bay',
    slug: 'atithi-bayfront-mumbai',
    languageCode: 'mr-IN',
    translationFallbackUsed: false,
    seoTitle: 'Localized Hotel SEO',
    seoDescription: 'Localized hotel description.',
    hotelName: 'Localized Atithi Bayfront',
    description: 'Localized public hotel content.',
    starRating: 5,
    checkInTime: '14:00',
    checkOutTime: '11:00',
    address: { addressLine1: 'Apollo Bunder Road', city: 'Mumbai', state: 'Maharashtra', postalCode: '400001', country: 'India' },
    amenities: ['Sea view'],
    roomTypes: [roomMock()],
    reviewSummary: {
      averageRating: 4.8,
      totalReviews: 742,
      recentReviews: [{ reviewId: 'review-1', hotelId: 'h-mumbai-bay', reviewerName: 'Asha', rating: 5, comment: 'Great stay.', submittedOnUtc: '2026-05-30T10:00:00Z' }],
    },
    currencyCode: 'INR',
    imageUrls: ['hotel.jpg', 'hotel-2.jpg'],
    lowestPricePerNight: 9200,
    city: 'Mumbai',
    state: 'Maharashtra',
    country: 'India',
    payAtHotelAvailable: true,
    onlinePaymentAvailable: true,
    policies: ['Policy'],
  };
}

function roomMock() {
  return {
    roomTypeId: 'r-mum-deluxe',
    hotelId: 'h-mumbai-bay',
    roomTypeName: 'Localized Deluxe Room',
    description: 'Localized room content.',
    baseOccupancy: 2,
    maxOccupancy: 2,
    maxAdults: 2,
    maxChildren: 0,
    baseRate: 9200,
    imageUrls: ['room.jpg'],
    availableRooms: 3,
    amenities: ['Sea view', 'Breakfast included'],
    ratePlans: [{
      ratePlanId: 'rate-flex',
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
  };
}

function availabilityMock(request: CustomerAvailabilitySearchRequest) {
  return {
    hotelId: request.hotelId,
    checkInDate: request.checkInDate,
    checkoutDate: request.checkoutDate,
    nights: 3,
    roomsRequested: request.rooms,
    adults: request.adults,
    children: request.children ?? 0,
    currencyCode: 'INR',
    message: 'Available',
    options: [{
      optionId: 'option-deluxe',
      quoteId: 'quote-deluxe',
      hotelId: request.hotelId,
      roomTypeId: 'r-mum-deluxe',
      roomTypeName: 'Localized Deluxe Room',
      ratePlanId: 'rate-flex',
      ratePlanName: 'Flexible',
      availableRooms: 3,
      nights: 3,
      rooms: 1,
      adults: request.adults,
      children: request.children ?? 0,
      extraBeds: 0,
      currencyCode: 'INR',
      roomCharges: 27600,
      discountAmount: 0,
      taxAmount: 4968,
      grandTotalAmount: 32568,
      advanceRequiredAmount: 0,
      balanceAmount: 32568,
      cancellationPolicy: {
        policyName: 'Flexible',
        summary: 'Free cancellation before 24 hours.',
        refundAllowed: true,
        freeCancellationBeforeHours: 24,
        chargeType: 'Percentage',
        chargeValue: 0,
      },
    }],
  };
}

function bookingDraft(): BookingDraft {
  return {
    hotelId: 'h-mumbai-bay',
    hotelName: 'Localized Atithi Bayfront',
    roomTypeId: 'r-mum-deluxe',
    roomTypeName: 'Localized Deluxe Room',
    checkIn: '2026-06-02',
    checkOut: '2026-06-05',
    guestCount: 2,
    rooms: 1,
    basePricePerNight: 9200,
  };
}
