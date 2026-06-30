import { ComponentFixture, TestBed } from '@angular/core/testing';
import type { BookingDraft } from '../../../core/models/booking.model';
import { PriceBreakdownComponent } from './price-breakdown.component';

describe('PriceBreakdownComponent', () => {
  let fixture: ComponentFixture<PriceBreakdownComponent>;
  const draft: BookingDraft = {
    hotelId: 'hotel-1',
    hotelName: 'Sai Dwarka Ashirwad',
    roomTypeId: 'deluxe-room',
    roomTypeName: 'Deluxe Room',
    ratePlanId: 'rp-flex',
    ratePlanName: 'Flexible Web Rate',
    checkIn: '2026-06-01',
    checkOut: '2026-06-04',
    guestCount: 2,
    rooms: 1,
    basePricePerNight: 10000,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PriceBreakdownComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(PriceBreakdownComponent);
    fixture.componentRef.setInput('draft', draft);
    fixture.componentRef.setInput('couponCode', 'SUNSET10');
    fixture.detectChanges();
  });

  it('renders discount, tax, service fee, and total', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Rate plan: Flexible Web Rate');
    expect(text).toContain('Coupon discount');
    expect(text).toContain('Taxes and hotel fees');
    expect(text).toContain('Service fee');
    expect(text).toContain('Total');
  });

  it('shows the selected room quantity with plural text', () => {
    fixture.componentRef.setInput('draft', { ...draft, rooms: 2 });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('2 rooms');
  });
});
