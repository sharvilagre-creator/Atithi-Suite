import { ComponentFixture, TestBed } from '@angular/core/testing';
import type { RoomType } from '../../../core/models/room.model';
import { RoomCardComponent } from './room-card.component';

describe('RoomCardComponent', () => {
  let fixture: ComponentFixture<RoomCardComponent>;
  const room: RoomType = {
    roomTypeId: 'deluxe-room',
    hotelId: 'hotel-1',
    name: 'Deluxe Room',
    description: 'Sea-breeze comfort.',
    maxGuests: 2,
    basePricePerNight: 9800,
    imageUrls: ['room.jpg'],
    isActive: true,
    sizeSqFt: 260,
    bedType: 'King bed',
    availableRooms: 4,
    ratePlanId: 'rate-flex',
    ratePlanName: 'Flexible Web Rate',
    availabilityOptionId: 'option-flex',
    quoteId: 'quote-flex',
    features: ['Rain shower'],
    refundable: true,
    breakfastIncluded: false,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RoomCardComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomCardComponent);
    fixture.componentRef.setInput('room', room);
    fixture.detectChanges();
  });

  it('renders room metadata and price', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Deluxe Room');
    expect(text).toContain('Up to 2 guests');
    expect(text).toContain('Rate plan: Flexible Web Rate');
    expect(text).toContain('Book Now');
  });

  it('labels catalog rooms without live availability as availability checks', () => {
    fixture.componentRef.setInput('room', {
      ...room,
      ratePlanId: undefined,
      ratePlanName: undefined,
      availabilityOptionId: undefined,
      quoteId: undefined,
    });
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Check Availability');
    expect(text).not.toContain('Book Now');
  });

  it('emits details and booking actions', () => {
    const details = vi.fn();
    const booking = vi.fn();
    fixture.componentInstance.viewDetails.subscribe(details);
    fixture.componentInstance.bookNow.subscribe(booking);

    fixture.componentInstance.viewDetails.emit(room);
    fixture.componentInstance.bookNow.emit(room);

    expect(details).toHaveBeenCalledWith(room);
    expect(booking).toHaveBeenCalledWith(room);
  });
});
