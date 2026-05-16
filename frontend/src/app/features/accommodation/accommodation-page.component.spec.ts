import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Room } from '../../core/models/customer-hotel.model';
import { AccommodationPageComponent } from './accommodation-page.component';

describe('AccommodationPageComponent', () => {
  let fixture: ComponentFixture<AccommodationPageComponent>;
  let draftService: { set: ReturnType<typeof vi.fn> };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    draftService = { set: vi.fn() };
    router = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [AccommodationPageComponent],
      providers: [
        { provide: LuxuryHotelService, useValue: { getRooms: () => of([roomMock()]), createDraft: vi.fn(() => ({ hotelId: 'hotel-1' })) } },
        { provide: BookingDraftService, useValue: draftService },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AccommodationPageComponent);
    fixture.detectChanges();
  });

  it('renders all loaded room cards', () => {
    expect(fixture.nativeElement.textContent).toContain('Deluxe Room');
    expect(fixture.nativeElement.textContent).toContain('Book Now');
  });

  it('routes to details and stores draft for booking', () => {
    fixture.componentInstance.viewRoom(roomMock());
    fixture.componentInstance.bookRoom(roomMock());

    expect(router.navigate).toHaveBeenCalledWith(['/accommodation', 'deluxe-room']);
    expect(draftService.set).toHaveBeenCalled();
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
