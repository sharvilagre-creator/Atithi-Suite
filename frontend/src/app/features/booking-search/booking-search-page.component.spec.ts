import { convertToParamMap, ActivatedRoute, Router } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Room } from '../../core/models/customer-hotel.model';
import { BookingSearchPageComponent } from './booking-search-page.component';

describe('BookingSearchPageComponent', () => {
  it('hydrates query params and renders matching rooms', async () => {
    const { fixture } = await setup([roomMock()], {
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guests: '2',
      rooms: '1',
    });

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Mumbai stays');
    expect(text).toContain('Deluxe Room');
  });

  it('renders the empty state when no rooms match', async () => {
    const { fixture } = await setup([], { destination: 'Delhi' });

    expect(fixture.nativeElement.textContent).toContain('No rooms found');
  });

  it('stores a booking draft when Book Now is selected', async () => {
    const { fixture, draftService } = await setup([roomMock()], {});

    fixture.componentInstance.bookRoom(roomMock());

    expect(draftService.set).toHaveBeenCalled();
  });
});

async function setup(rooms: Room[], queryParams: Record<string, string>) {
  TestBed.resetTestingModule();
  const draftService = { set: vi.fn() };
  const hotelService = {
    getDefaultSearch: () => ({ destination: 'Mumbai', checkIn: '2026-06-01', checkOut: '2026-06-03', guests: 2, rooms: 1, promoCode: '' }),
    searchRooms: vi.fn(() => of(rooms)),
    createDraft: vi.fn(() => ({ hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', roomTypeId: 'deluxe-room', roomTypeName: 'Deluxe Room', checkIn: '2026-06-01', checkOut: '2026-06-03', guestCount: 2, basePricePerNight: 9800 })),
  };
  const router = { navigate: vi.fn() };

  await TestBed.configureTestingModule({
    imports: [BookingSearchPageComponent],
    providers: [
      { provide: ActivatedRoute, useValue: { queryParamMap: of(convertToParamMap(queryParams)) } },
      { provide: Router, useValue: router },
      { provide: LuxuryHotelService, useValue: hotelService },
      { provide: BookingDraftService, useValue: draftService },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(BookingSearchPageComponent);
  fixture.detectChanges();
  return { fixture, draftService, router };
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
    features: ['Rain shower'],
    refundable: true,
    breakfastIncluded: false,
    longDescription: 'Long room',
    capacityLabel: 'Up to 2 guests',
    policies: ['Policy'],
    gallery: ['room.jpg'],
  };
}
