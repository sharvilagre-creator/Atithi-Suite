import { ComponentFixture, TestBed } from '@angular/core/testing';
import type { BookingDraft } from '../../../core/models/booking.model';
import { BookingSummaryComponent } from './booking-summary.component';

describe('BookingSummaryComponent', () => {
  let fixture: ComponentFixture<BookingSummaryComponent>;
  const draft: BookingDraft = {
    hotelId: 'hotel-1',
    hotelName: 'Sai Dwarka Ashirwad, Mumbai',
    roomTypeId: 'deluxe-room',
    roomTypeName: 'Deluxe Room',
    ratePlanId: 'rp-flex',
    ratePlanName: 'Flexible Web Rate',
    checkIn: '2026-06-01',
    checkOut: '2026-06-04',
    guestCount: 2,
    rooms: 1,
    basePricePerNight: 9800,
    roomImageUrl: 'room.jpg',
    location: 'Juhu Beach, Mumbai',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BookingSummaryComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BookingSummaryComponent);
    fixture.componentRef.setInput('draft', draft);
    fixture.detectChanges();
  });

  it('renders selected stay details and calculated nights', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sai Dwarka Ashirwad, Mumbai');
    expect(text).toContain('Deluxe Room');
    expect(text).toContain('Rate plan: Flexible Web Rate');
    expect(text).toContain('2 guests, 1 room');
    expect(text).toContain('Nights');
    expect(text).toContain('3');
  });

  it('pluralizes multiple selected rooms', () => {
    fixture.componentRef.setInput('draft', { ...draft, guestCount: 3, rooms: 2 });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('3 guests, 2 rooms');
  });
});
