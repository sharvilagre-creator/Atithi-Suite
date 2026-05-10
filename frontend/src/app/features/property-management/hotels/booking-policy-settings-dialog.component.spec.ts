import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BookingPolicySettingsDialogComponent } from './booking-policy-settings-dialog.component';

describe('BookingPolicySettingsDialogComponent', () => {
  let fixture: ComponentFixture<BookingPolicySettingsDialogComponent>;

  const hotel = {
    hotelId: 'hotel-1',
    hotelCode: 'HTL001',
    hotelName: 'Atithi Grand',
    defaultCurrencyCode: 'INR',
    status: 'Active',
    isDefaultHotel: false,
    createdOnUtc: '2026-05-05T00:00:00Z',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BookingPolicySettingsDialogComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BookingPolicySettingsDialogComponent);
    fixture.componentInstance.hotels = [hotel];
    fixture.componentInstance.cancellationPolicies = [
      { id: '101', code: 'FLEX_24H', name: 'Flexible 24 Hours', status: 'Active' },
    ];
    fixture.detectChanges();
  });

  it('renders default fields and lookup options', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Hotel *');
    expect(text).toContain('ID Proof Required At *');
    expect(text).toContain('Minimum Guest Age *');
    expect(text).toContain('Default Cancellation Policy');
    expect(text).toContain('Flexible 24 Hours');
    expect(fixture.componentInstance.form.controls.idProofRequiredAt.value).toBe('CheckIn');
    expect(fixture.componentInstance.form.controls.minimumGuestAge.value).toBe(18);
  });

  it('emits save payload and clears child age when children are not allowed', () => {
    const saved = vi.spyOn(fixture.componentInstance.saved, 'emit');
    fixture.componentInstance.form.patchValue({
      hotelId: 'hotel-1',
      childrenAllowed: false,
      childAgeLimit: 12,
      minimumGuestAge: 21,
    });

    fixture.componentInstance.submit();

    expect(saved).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'hotel-1',
      minimumGuestAge: 21,
      childrenAllowed: false,
      childAgeLimit: null,
    }));
  });

  it('marks required and range errors without saving', () => {
    const saved = vi.spyOn(fixture.componentInstance.saved, 'emit');
    fixture.componentInstance.form.patchValue({
      hotelId: '',
      minimumGuestAge: -1,
      childAgeLimit: -1,
      termsAndConditions: 'T'.repeat(4001),
    });

    fixture.componentInstance.submit();
    fixture.detectChanges();

    expect(saved).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Hotel is required');
    expect(fixture.nativeElement.textContent).toContain('Age must be 0 or more');
    expect(fixture.nativeElement.textContent).toContain('Child age limit must be 0 or more');
  });

  it('emits dirty cancel state', () => {
    const cancel = vi.spyOn(fixture.componentInstance.cancel, 'emit');
    fixture.componentInstance.form.patchValue({ minimumGuestAge: 19 });
    fixture.componentInstance.form.markAsDirty();

    fixture.componentInstance.requestCancel();

    expect(cancel).toHaveBeenCalledWith(true);
  });
});
