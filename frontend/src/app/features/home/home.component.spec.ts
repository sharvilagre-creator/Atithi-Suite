import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { BookingSearchQuery, Hotel, Room } from '../../core/models/customer-hotel.model';
import { HomeComponent } from './home.component';

describe('HomeComponent', () => {
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HomeComponent],
      providers: [
        provideRouter([]),
        BookingDraftService,
        { provide: LuxuryHotelService, useValue: luxuryHotelMock() },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  it('renders the premium home sections and booking CTA', () => {
    const fixture = TestBed.createComponent(HomeComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sai Dwarka Ashirwad');
    expect(text).toContain('Accommodation');
    expect(text).toContain('Food & Beverage');
    expect(text).toContain('Testimonials');
  });

  it('renders empty room state while preserving public home content', () => {
    const fixture = TestBed.createComponent(HomeComponent);
    fixture.detectChanges();

    fixture.componentInstance.featuredRooms.set([]);
    fixture.componentInstance.loadingRooms.set(false);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sai Dwarka Ashirwad');
    expect(text).toContain('No rooms available right now.');
  });

  it('navigates search criteria to the booking search page', () => {
    const fixture = TestBed.createComponent(HomeComponent);
    const query: BookingSearchQuery = {
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: '',
    };

    fixture.componentInstance.searchAvailability(query);

    expect(router.navigate).toHaveBeenCalledWith(['/booking-search'], { queryParams: query });
  });
});

function luxuryHotelMock() {
  const hotel: Hotel = {
    id: 'hotel-1',
    name: 'Sai Dwarka Ashirwad',
    shortName: 'Sai Dwarka Ashirwad',
    location: 'Juhu Beach, Mumbai',
    city: 'Mumbai',
    address: 'Juhu',
    phone: '123',
    email: 'hotel@example.com',
    established: '1962',
    heroImageUrl: 'hero.jpg',
    logoText: 'Sai Dwarka Ashirwad',
    tagline: 'Small enough to listen, big enough to serve',
    description: 'Beach hotel',
    locations: ['Mumbai', 'Shirdi'],
    amenities: [],
  };
  const room = roomMock();

  return {
    getDefaultSearch: () => ({ destination: 'Mumbai', checkIn: '2026-06-01', checkOut: '2026-06-03', guests: 2, rooms: 1, promoCode: '' }),
    getHotel: () => of(hotel),
    getFeaturedRooms: () => of([room]),
    getDiningVenues: () => of([{ id: 'aqua', title: 'Aqua', subtitle: 'Coffee Shop', description: 'Dining', imageUrl: 'dining.jpg', hours: '24 hours' }]),
    getStoryFeatures: () => of([{ id: 'banquets', eyebrow: 'Banquets', title: 'Conferences', description: 'Events', imageUrl: 'event.jpg', routeLabel: 'Plan' }]),
    getGallery: () => of([{ id: 'g1', category: 'Rooms', title: 'Room', alt: 'Room', imageUrl: 'room.jpg', featured: true }]),
    getReviews: () => of([{ id: 'r1', name: 'Aarav', city: 'Mumbai', rating: 5, title: 'Lovely', comment: 'Great stay', stayDate: 'May 2026' }]),
    createDraft: vi.fn(),
  };
}

function roomMock(): Room {
  return {
    roomTypeId: 'deluxe-room',
    hotelId: 'hotel-1',
    slug: 'deluxe-room',
    name: 'Deluxe Room',
    description: 'Room',
    maxGuests: 2,
    basePricePerNight: 9800,
    imageUrls: ['room.jpg'],
    isActive: true,
    sizeSqFt: 260,
    bedType: 'King',
    availableRooms: 2,
    ratePlanId: 'rate-flex',
    ratePlanName: 'Flexible Web Rate',
    availabilityOptionId: 'option-deluxe',
    quoteId: 'quote-deluxe',
    features: ['Rain shower'],
    refundable: true,
    breakfastIncluded: false,
    longDescription: 'Long room',
    capacityLabel: 'Up to 2 guests',
    policies: ['Policy'],
    gallery: ['room.jpg'],
  };
}
