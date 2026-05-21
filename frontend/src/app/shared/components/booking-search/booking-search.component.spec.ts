import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BookingSearchComponent } from './booking-search.component';

describe('BookingSearchComponent', () => {
  let fixture: ComponentFixture<BookingSearchComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BookingSearchComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BookingSearchComponent);
    fixture.detectChanges();
  });

  it('emits valid search criteria', () => {
    const emitted = vi.fn();
    fixture.componentInstance.search.subscribe(emitted);
    fixture.componentInstance.form.patchValue({
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: 'SUNSET10',
    });

    fixture.componentInstance.submit();

    expect(emitted).toHaveBeenCalledWith({
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-03',
      guests: 2,
      rooms: 1,
      promoCode: 'SUNSET10',
    });
  });

  it('shows validation when check-out is not after check-in', () => {
    const emitted = vi.fn();
    fixture.componentInstance.search.subscribe(emitted);
    fixture.componentInstance.form.patchValue({
      checkIn: '2026-06-03',
      checkOut: '2026-06-03',
    });

    fixture.componentInstance.submit();
    fixture.detectChanges();

    expect(emitted).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Check-out must be after check-in.');
  });
});
