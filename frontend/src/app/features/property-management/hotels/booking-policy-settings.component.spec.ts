import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, of, throwError } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { HotelBookingPolicySettingsService } from '../../../core/services/hotel-booking-policy-settings.service';
import { TranslationService } from '../../../core/services/translation.service';
import { BookingPolicySettingsComponent } from './booking-policy-settings.component';
import type { HotelBookingPolicySettingsRow } from '../../../core/models/hotel-booking-policy-settings.model';

class FakeTranslationService {
  private readonly labels: Record<string, string> = {
    'common.actions': 'Actions',
    'common.all': 'All',
    'common.delete': 'Delete',
    'common.edit': 'Edit',
    'common.no': 'No',
    'common.search': 'Search',
    'common.status': 'Status',
    'common.yes': 'Yes',
    'hotelSettings.addBookingPolicy': 'Add Policy',
    'hotelSettings.childrenAllowed': 'Children Allowed',
    'hotelSettings.defaultCancellationPolicy': 'Default Cancellation Policy',
    'hotelSettings.defaultNoShowPolicy': 'Default No-show Policy',
    'hotelSettings.idProofAt.Both': 'Both',
    'hotelSettings.idProofRequired': 'ID Proof Required',
    'hotelSettings.idProofRequiredAt': 'ID Proof Required At',
    'hotelSettings.minimumGuestAge': 'Minimum Guest Age',
    'hotelSettings.noBookingPoliciesFound': 'No booking policy settings found',
    'hotelSettings.petsAllowed': 'Pets Allowed',
    'hotelSettings.smokingAllowed': 'Smoking Allowed',
    'hotelSettings.unableToLoadBookingPolicies': 'Unable to load booking policy settings',
    'master.hotelName': 'Hotel Name',
    'master.value.active': 'Active',
    'master.value.inactive': 'Inactive',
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

describe('BookingPolicySettingsComponent', () => {
  let fixture: ComponentFixture<BookingPolicySettingsComponent>;
  let createResult$: Observable<HotelBookingPolicySettingsRow>;
  let listResult$: Observable<{ items: HotelBookingPolicySettingsRow[]; totalCount: number; page: number; pageSize: number; size: number }>;
  let deleteSetting: ReturnType<typeof vi.fn>;

  const hotel = {
    hotelId: 'hotel-1',
    hotelCode: 'HTL001',
    hotelName: 'Atithi Grand',
    defaultCurrencyCode: 'INR',
    status: 'Active',
    isDefaultHotel: false,
    createdOnUtc: '2026-05-05T00:00:00Z',
  };

  const row: HotelBookingPolicySettingsRow = {
    id: 'setting-1',
    hotelId: 'hotel-1',
    hotelCode: 'HTL001',
    hotelName: 'Atithi Grand',
    idProofRequired: true,
    idProofRequiredAt: 'Both',
    minimumGuestAge: 18,
    childrenAllowed: true,
    childAgeLimit: 12,
    petsAllowed: false,
    smokingAllowed: false,
    unmarriedCouplesAllowed: true,
    localIdAllowed: true,
    defaultCancellationPolicyId: 101,
    defaultCancellationPolicyName: 'Flexible 24 Hours',
    defaultNoShowPolicyId: 102,
    defaultNoShowPolicyName: 'One Night No-show',
    status: 'Active',
  };

  beforeEach(async () => {
    createResult$ = of(row);
    listResult$ = of({ items: [row], totalCount: 1, page: 1, pageSize: 8, size: 8 });
    deleteSetting = vi.fn(() => of(void 0));

    await TestBed.configureTestingModule({
      imports: [BookingPolicySettingsComponent],
      providers: [
        {
          provide: HotelBookingPolicySettingsService,
          useValue: {
            listSettings: () => listResult$,
            createSetting: () => createResult$,
            updateSetting: () => of(row),
            deleteSetting,
          },
        },
        {
          provide: HotelPropertyService,
          useValue: {
            listHotels: () => of({ items: [hotel], totalCount: 1, page: 1, pageSize: 100, size: 100 }),
            listCancellationPolicies: () => of([{ id: '101', code: 'FLEX_24H', name: 'Flexible 24 Hours', status: 'Active' }]),
          },
        },
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();
  });

  function createComponent() {
    fixture = TestBed.createComponent(BookingPolicySettingsComponent);
    fixture.detectChanges();
  }

  it('renders required grid columns and row values', () => {
    createComponent();
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Hotel Name');
    expect(text).toContain('ID Proof Required');
    expect(text).toContain('ID Proof Required At');
    expect(text).toContain('Minimum Guest Age');
    expect(text).toContain('Default Cancellation Policy');
    expect(text).toContain('Default No-show Policy');
    expect(text).toContain('Atithi Grand');
    expect(text).toContain('Flexible 24 Hours');
  });

  it('renders empty state', () => {
    listResult$ = of({ items: [], totalCount: 0, page: 1, pageSize: 8, size: 8 });

    createComponent();

    expect(fixture.nativeElement.textContent).toContain('No booking policy settings found');
  });

  it('renders load error state', () => {
    listResult$ = throwError(() => ({ error: { message: 'Unable to load policies.' } }));

    createComponent();

    expect(fixture.nativeElement.textContent).toContain('Unable to load booking policy settings');
    expect(fixture.nativeElement.textContent).toContain('Unable to load policies.');
  });

  it('opens add dialog with defaults', () => {
    createComponent();
    const add = Array.from(fixture.nativeElement.querySelectorAll('button')).find(
      item => (item as HTMLButtonElement).textContent?.trim() === 'Add Policy'
    ) as HTMLButtonElement;

    add.click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Add Policy');
    expect(fixture.componentInstance.dialogOpen()).toBe(true);
  });

  it('shows save errors without closing dialog', () => {
    createResult$ = throwError(() => ({ error: { message: 'Duplicate booking policy settings.' } }));
    createComponent();
    fixture.componentInstance.openDialog();
    fixture.detectChanges();

    fixture.componentInstance.saveSetting({
      hotelId: 'hotel-1',
      idProofRequired: true,
      idProofRequiredAt: 'CheckIn',
      minimumGuestAge: 18,
      childrenAllowed: true,
      childAgeLimit: 12,
      petsAllowed: false,
      smokingAllowed: false,
      unmarriedCouplesAllowed: true,
      localIdAllowed: true,
      status: 'Active',
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Duplicate booking policy settings.');
    expect(fixture.componentInstance.dialogOpen()).toBe(true);
  });

  it('confirms delete and reloads list', () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true);
    createComponent();

    fixture.componentInstance.deleteSetting(row);
    fixture.detectChanges();

    expect(confirm).toHaveBeenCalledWith('Delete booking policy settings for Atithi Grand?');
    expect(deleteSetting).toHaveBeenCalledWith('setting-1');
    expect(fixture.nativeElement.textContent).toContain('Booking policy settings deleted.');
    confirm.mockRestore();
  });
});
