import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Room } from '../../core/models/customer-hotel.model';
import { RoomDetailsComponent } from './room-details.component';

describe('RoomDetailsComponent', () => {
  let fixture: ComponentFixture<RoomDetailsComponent>;
  let draftService: { addRoomLine: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(async () => {
    draftService = { addRoomLine: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [RoomDetailsComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ roomId: 'deluxe-room' }),
              queryParamMap: convertToParamMap({ checkIn: '2026-06-01', checkOut: '2026-06-04', guests: '3', rooms: '2' }),
            },
          },
        },
        {
          provide: LuxuryHotelService,
          useValue: {
            getDefaultSearch: () => ({ destination: 'Mumbai', checkIn: '2026-06-01', checkOut: '2026-06-03', guests: 2, rooms: 1, promoCode: '' }),
            getRoom: () => of(roomMock()),
            createDraft: vi.fn(() => ({ hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', roomTypeId: 'deluxe-room', roomTypeName: 'Deluxe Room', checkIn: '2026-06-01', checkOut: '2026-06-04', guestCount: 2, basePricePerNight: 9800 })),
            calculatePrice: vi.fn(() => ({ baseAmount: 29400, taxAmount: 5292, serviceFee: 900, totalAmount: 35592 })),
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
                  title: 'Loved the room',
                  comment: 'Approved public review',
                  submittedOnUtc: '2026-05-30T10:00:00Z',
                },
              ],
            })),
          },
        },
        { provide: BookingDraftService, useValue: draftService },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(RoomDetailsComponent);
    fixture.detectChanges();
  });

  it('renders gallery, calendar, policies, and price summary', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Deluxe Room');
    expect(text).toContain('Availability calendar');
    expect(text).toContain('Policies');
    expect(text).toContain('Guest reviews');
    expect(text).toContain('Loved the room');
    expect(text).toContain('Price summary');
    expect(text).toContain('Rate plan: Flexible Web Rate');
    expect(text).toContain('2026-06-01 to 2026-06-04');
    expect(text).toContain('3 guests, 2 rooms');
  });

  it('renders loading and not-found detail states', () => {
    fixture.componentInstance.loading.set(true);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.animate-pulse').length).toBeGreaterThan(0);

    fixture.componentInstance.room.set(null);
    fixture.componentInstance.loading.set(false);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Room not found');
  });

  it('changes selected gallery image and stores draft when booking', () => {
    fixture.componentInstance.selectedImage.set('second.jpg');
    fixture.componentInstance.bookNow();

    expect(fixture.componentInstance.selectedImage()).toBe('second.jpg');
    expect(draftService.addRoomLine).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/new']);
  });

  it('routes stale room details to availability search before booking', () => {
    fixture.componentInstance.room.set({
      ...roomMock(),
      ratePlanId: undefined,
      ratePlanName: undefined,
      availabilityOptionId: undefined,
      quoteId: undefined,
    });
    fixture.detectChanges();

    fixture.componentInstance.bookNow();

    expect(draftService.addRoomLine).not.toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/booking-search'], {
      queryParams: expect.objectContaining({ checkIn: '2026-06-01', checkOut: '2026-06-04' }),
    });
  });

  it('keeps room details present across desktop, tablet, and mobile widths', () => {
    verifyResponsiveSurface(fixture, ['Deluxe Room', 'Guest reviews', 'Price summary']);
  });
});

function roomMock(): Room {
  return {
    roomTypeId: 'deluxe-room',
    hotelId: 'hotel-1',
    slug: 'deluxe-room',
    name: 'Deluxe Room',
    description: 'Room',
    maxGuests: 2,
    basePricePerNight: 9800,
    imageUrls: ['room.jpg', 'second.jpg'],
    isActive: true,
    sizeSqFt: 260,
    bedType: 'King',
    availableRooms: 2,
    ratePlanId: 'rp-flex',
    ratePlanName: 'Flexible Web Rate',
    availabilityOptionId: 'option-flex',
    quoteId: 'quote-flex',
    features: ['Rain shower'],
    refundable: true,
    breakfastIncluded: false,
    longDescription: 'Long room',
    capacityLabel: 'Up to 2 guests',
    policies: ['Policy'],
    gallery: ['room.jpg', 'second.jpg'],
  };
}

function verifyResponsiveSurface(fixture: ComponentFixture<RoomDetailsComponent>, snippets: string[]) {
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
