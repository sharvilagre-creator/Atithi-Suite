import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslationService } from '../../../core/services/translation.service';
import { BookingPolicySettingsDialogComponent } from './booking-policy-settings-dialog.component';

class FakeTranslationService {
  private readonly labels: Record<string, string> = {
    'common.cancel': 'Cancel',
    'common.save': 'Save',
    'common.status': 'Status',
    'hotelSettings.addBookingPolicy': 'Add Booking Policy',
    'hotelSettings.ageInvalid': 'Age must be 0 or more',
    'hotelSettings.bookingPolicyFlags': 'Booking Policy Flags',
    'hotelSettings.childAgeInvalid': 'Child age limit must be 0 or more',
    'hotelSettings.childAgeLimit': 'Child Age Limit',
    'hotelSettings.childrenAllowed': 'Children Allowed',
    'hotelSettings.defaultCancellationPolicy': 'Default Cancellation Policy',
    'hotelSettings.defaultNoShowPolicy': 'Default No-show Policy',
    'hotelSettings.idProofAt.Booking': 'Booking',
    'hotelSettings.idProofAt.Both': 'Both',
    'hotelSettings.idProofAt.CheckIn': 'Check-in',
    'hotelSettings.idProofRequired': 'ID Proof Required',
    'hotelSettings.idProofRequiredAt': 'ID Proof Required At',
    'hotelSettings.localIdAllowed': 'Local ID Allowed',
    'hotelSettings.minimumGuestAge': 'Minimum Guest Age',
    'hotelSettings.petsAllowed': 'Pets Allowed',
    'hotelSettings.privacyPolicyText': 'Privacy Policy Text',
    'hotelSettings.smokingAllowed': 'Smoking Allowed',
    'hotelSettings.termsAndConditions': 'Terms and Conditions',
    'hotelSettings.unmarriedCouplesAllowed': 'Unmarried Couples Allowed',
    'master.hotel': 'Hotel',
    'master.selectHotel': 'Select Hotel',
    'master.value.active': 'Active',
    'master.value.inactive': 'Inactive',
    'master.value.none': 'None',
    'propertySetup.hotelRequired': 'Hotel is required',
  };

  translate(key: string, params?: Record<string, string | number>) {
    return this.interpolate(this.labels[key] ?? key, params);
  }

  translateOrDefault(key: string | undefined, fallback: string, params?: Record<string, string | number>) {
    return this.interpolate(key ? this.labels[key] ?? fallback : fallback, params);
  }

  private interpolate(value: string, params?: Record<string, string | number>) {
    return Object.entries(params ?? {}).reduce(
      (message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)),
      value
    );
  }
}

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
      providers: [{ provide: TranslationService, useClass: FakeTranslationService }],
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
