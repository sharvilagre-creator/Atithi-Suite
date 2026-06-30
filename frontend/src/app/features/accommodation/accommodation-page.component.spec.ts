import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Room } from '../../core/models/customer-hotel.model';
import { AccommodationPageComponent } from './accommodation-page.component';

describe('AccommodationPageComponent', () => {
  let fixture: ComponentFixture<AccommodationPageComponent>;
  let draftService: { addRoomLine: ReturnType<typeof vi.fn> };
  let router: { navigate: ReturnType<typeof vi.fn> };
  let title: { setTitle: ReturnType<typeof vi.fn> };
  let meta: { updateTag: ReturnType<typeof vi.fn>; removeTag: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    draftService = { addRoomLine: vi.fn() };
    router = { navigate: vi.fn() };
    title = { setTitle: vi.fn() };
    meta = { updateTag: vi.fn(), removeTag: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [AccommodationPageComponent],
      providers: [
        {
          provide: LuxuryHotelService,
          useValue: {
            getDefaultSearch: () => ({ destination: 'Mumbai', checkIn: '2026-06-01', checkOut: '2026-06-03', guests: 2, rooms: 1, promoCode: '' }),
            getRooms: () => of([roomMock()]),
            createDraft: vi.fn(() => ({ hotelId: 'hotel-1' })),
          },
        },
        {
          provide: CustomerBookingApiService,
          useValue: {
            getHotelReviews: vi.fn(() => of({
              averageRating: 4.8,
              totalReviews: 1,
              recentReviews: [
                {
                  reviewId: 'review-1',
                  hotelId: 'hotel-1',
                  reviewerName: 'Asha',
                  rating: 5,
                  title: 'Approved review',
                  comment: 'Customer-safe review.',
                  submittedOnUtc: '2026-05-30T10:00:00Z',
                },
              ],
            })),
          },
        },
        { provide: BookingDraftService, useValue: draftService },
        { provide: Router, useValue: router },
        { provide: Title, useValue: title },
        { provide: Meta, useValue: meta },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AccommodationPageComponent);
    fixture.detectChanges();
  });

  it('renders all loaded room cards', () => {
    expect(fixture.nativeElement.textContent).toContain('Deluxe Room');
    expect(fixture.nativeElement.textContent).toContain('Book Now');
    expect(fixture.nativeElement.textContent).toContain('Approved review');
  });

  it('renders loading and empty accommodation states', () => {
    fixture.componentInstance.loading.set(true);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.animate-pulse').length).toBeGreaterThan(0);

    fixture.componentInstance.rooms.set([]);
    fixture.componentInstance.loading.set(false);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No accommodation is available.');
  });

  it('routes to details and stores draft for booking', () => {
    fixture.componentInstance.viewRoom(roomMock());
    fixture.componentInstance.bookRoom(roomMock());

    expect(router.navigate).toHaveBeenCalledWith(['/accommodation', 'deluxe-room']);
    expect(draftService.addRoomLine).toHaveBeenCalled();
  });

  it('routes catalog-only rooms to live availability search before booking', () => {
    fixture.componentInstance.bookRoom(catalogRoomMock());

    expect(draftService.addRoomLine).not.toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/booking-search'], {
      queryParams: expect.objectContaining({ destination: 'Mumbai' }),
    });
  });

  it('applies localized SEO metadata without changing the English room slug', () => {
    expect(title.setTitle).toHaveBeenCalledWith('Localized Deluxe SEO');
    expect(meta.updateTag).toHaveBeenCalledWith({ name: 'description', content: 'Localized deluxe description.' });

    fixture.componentInstance.viewRoom(roomMock());
    expect(router.navigate).toHaveBeenCalledWith(['/accommodation', 'deluxe-room']);
  });

  it('keeps accommodation cards and reviews present across desktop, tablet, and mobile widths', () => {
    verifyResponsiveSurface(fixture, ['Deluxe Room', 'Book Now', 'Approved review']);
  });
});

function roomMock(): Room {
  return {
    roomTypeId: 'deluxe-room',
    hotelId: 'hotel-1',
    slug: 'deluxe-room',
    languageCode: 'mr-IN',
    translationFallbackUsed: false,
    seoTitle: 'Localized Deluxe SEO',
    seoDescription: 'Localized deluxe description.',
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

function catalogRoomMock(): Room {
  return {
    ...roomMock(),
    ratePlanId: undefined,
    ratePlanName: undefined,
    availabilityOptionId: undefined,
    quoteId: undefined,
  };
}

function verifyResponsiveSurface(fixture: ComponentFixture<AccommodationPageComponent>, snippets: string[]) {
  for (const width of [1280, 768, 390]) {
    Object.defineProperty(window, 'innerWidth', { configurable: true, value: width });
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    for (const snippet of snippets) {
      expect(host.textContent).toContain(snippet);
    }

    expect(host.querySelector('button, a')).toBeTruthy();
    expect(host.querySelector('[class*="grid"], [class*="flex"], [class*="max-w"]')).toBeTruthy();
  }
}
