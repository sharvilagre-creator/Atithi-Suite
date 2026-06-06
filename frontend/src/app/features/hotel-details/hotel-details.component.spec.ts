import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import type { CustomerHotelDetail, CustomerRoomType } from '../../core/models/customer-booking.model';
import { HotelDetailsComponent } from './hotel-details.component';

describe('HotelDetailsComponent', () => {
  let fixture: ComponentFixture<HotelDetailsComponent>;
  let hotelService: { getDefaultSearch: ReturnType<typeof vi.fn>; getHotel: ReturnType<typeof vi.fn> };
  let draftService: { set: ReturnType<typeof vi.fn> };
  let router: Router;
  let title: { setTitle: ReturnType<typeof vi.fn> };
  let meta: { updateTag: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    hotelService = {
      getDefaultSearch: vi.fn(() => ({ destination: 'Mumbai', checkIn: '2026-06-01', checkOut: '2026-06-04', adults: 2, children: 0, rooms: 1 })),
      getHotel: vi.fn(() => of(hotelMock())),
    };
    draftService = { set: vi.fn() };
    title = { setTitle: vi.fn() };
    meta = { updateTag: vi.fn() };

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
        { provide: CustomerBookingMockService, useValue: hotelService },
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
    expect(hotelService.getHotel).toHaveBeenCalledWith('h-mumbai-bay');
    expect(fixture.nativeElement.textContent).toContain('Localized Atithi Bayfront');
    expect(title.setTitle).toHaveBeenCalledWith('Localized Hotel SEO');
    expect(meta.updateTag).toHaveBeenCalledWith({ name: 'description', content: 'Localized hotel description.' });
    expect(meta.updateTag).toHaveBeenCalledWith({ property: 'og:url', content: '/hotels/atithi-bayfront-mumbai--h-mumbai-bay' });
  });

  it('stores localized content for booking without replacing the stable hotel id', () => {
    fixture.componentInstance.bookRoom(roomMock());

    expect(draftService.set).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'h-mumbai-bay',
      hotelName: 'Localized Atithi Bayfront',
      roomTypeId: 'r-mum-deluxe',
      roomTypeName: 'Localized Deluxe Room',
    }));
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/new']);
  });
});

function hotelMock(): CustomerHotelDetail {
  return {
    hotelId: 'h-mumbai-bay',
    slug: 'atithi-bayfront-mumbai',
    languageCode: 'mr-IN',
    translationFallbackUsed: false,
    seoTitle: 'Localized Hotel SEO',
    seoDescription: 'Localized hotel description.',
    name: 'Localized Atithi Bayfront',
    description: 'Localized public hotel content.',
    starRating: 5,
    checkInTime: '14:00',
    checkOutTime: '11:00',
    address: { addressLine1: 'Apollo Bunder Road', city: 'Mumbai', state: 'Maharashtra', pinCode: '400001', country: 'India' },
    amenities: ['Sea view'],
    roomTypes: [roomMock()],
    reviews: [{ reviewId: 'review-1', bookingId: 'booking-1', customerId: 'customer-1', customerName: 'Asha', rating: 5, comment: 'Great stay.', createdAt: '2026-05-30T10:00:00Z' }],
    isActive: true,
    ownerId: 'owner-1',
    propertyType: 'Hotel',
    reviewScore: 4.8,
    reviewCount: 742,
    popularityScore: 98,
    thumbnailUrl: 'hotel.jpg',
    imageUrls: ['hotel.jpg', 'hotel-2.jpg'],
    lowestPricePerNight: 9200,
    city: 'Mumbai',
    state: 'Maharashtra',
    shortDescription: 'Localized short description.',
    neighborhood: 'Colaba',
    isAvailable: true,
    freeCancellation: true,
    payAtProperty: true,
    highlights: ['Flexible cancellation'],
    policies: ['Policy'],
    mapArea: 'Colaba, Mumbai',
    nearbyPlaces: ['Gateway of India'],
  };
}

function roomMock(): CustomerRoomType {
  return {
    roomTypeId: 'r-mum-deluxe',
    hotelId: 'h-mumbai-bay',
    name: 'Localized Deluxe Room',
    description: 'Localized room content.',
    maxGuests: 2,
    basePricePerNight: 9200,
    imageUrls: ['room.jpg'],
    isActive: true,
    sizeSqFt: 355,
    bedType: 'King bed',
    availableRooms: 3,
    features: ['Sea view'],
    refundable: true,
    breakfastIncluded: true,
  };
}
