import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Room } from '../../core/models/customer-hotel.model';
import { RoomDetailsComponent } from './room-details.component';

describe('RoomDetailsComponent', () => {
  let fixture: ComponentFixture<RoomDetailsComponent>;
  let draftService: { set: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(async () => {
    draftService = { set: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [RoomDetailsComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ roomId: 'deluxe-room' }),
              queryParamMap: convertToParamMap({ checkIn: '2026-06-01', checkOut: '2026-06-04' }),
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
    expect(text).toContain('Price summary');
  });

  it('changes selected gallery image and stores draft when booking', () => {
    fixture.componentInstance.selectedImage.set('second.jpg');
    fixture.componentInstance.bookNow();

    expect(fixture.componentInstance.selectedImage()).toBe('second.jpg');
    expect(draftService.set).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/new']);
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
    features: ['Rain shower'],
    refundable: true,
    breakfastIncluded: false,
    longDescription: 'Long room',
    capacityLabel: 'Up to 2 guests',
    policies: ['Policy'],
    gallery: ['room.jpg', 'second.jpg'],
  };
}
