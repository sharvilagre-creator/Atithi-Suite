import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { TranslationService } from '../../../core/services/translation.service';
import { HotelListComponent } from './hotel-list.component';

class FakeTranslationService {
  translate(key: string) {
    return translations[key] ?? key;
  }

  translateOrDefault(_key: string | undefined, defaultValue: string, params?: Record<string, string | number>) {
    if (!params) return defaultValue;
    return Object.entries(params).reduce(
      (message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)),
      defaultValue
    );
  }
}

const translations: Record<string, string> = {
  'hotelList.activate': 'Activate',
  'hotelList.inactivate': 'Inactivate',
  'hotelList.setDefault': 'Set as Default',
  'hotelList.defaultBadge': 'Default',
  'common.delete': 'Delete',
  'common.edit': 'Edit',
  'common.no': 'No',
};

describe('HotelListComponent', () => {
  let fixture: ComponentFixture<HotelListComponent>;
  let listHotels: ReturnType<typeof vi.fn>;
  let activateHotel: ReturnType<typeof vi.fn>;
  let inactivateHotel: ReturnType<typeof vi.fn>;
  let setDefaultHotel: ReturnType<typeof vi.fn>;
  let deleteHotel: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    listHotels = vi.fn(() => of({ items: hotels(), totalCount: 3, page: 1, pageSize: 8, size: 8 }));
    activateHotel = vi.fn(() => of(void 0));
    inactivateHotel = vi.fn(() => of(void 0));
    setDefaultHotel = vi.fn(() => of(void 0));
    deleteHotel = vi.fn(() => of(void 0));

    await TestBed.configureTestingModule({
      imports: [HotelListComponent],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            hasPermission: (permission: string) => ['hotel.lifecycle.manage', 'hotel.delete'].includes(permission),
            hasAnyPermission: () => true,
          },
        },
        {
          provide: HotelPropertyService,
          useValue: {
            listHotels,
            activateHotel,
            inactivateHotel,
            setDefaultHotel,
            deleteHotel,
          },
        },
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(HotelListComponent);
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows the default badge instead of offering set-default for the current default hotel', () => {
    const component = fixture.componentInstance;
    const [defaultHotel] = component.hotels();

    expect(component.canSetDefault(defaultHotel)).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Default');
  });

  it('blocks inactivating the current default while another active hotel exists', () => {
    const component = fixture.componentInstance;
    const [defaultHotel] = component.hotels();

    component.toggleStatus(defaultHotel);

    expect(inactivateHotel).not.toHaveBeenCalled();
    expect(component.error()).toContain('Set another active hotel as default');
  });

  it('requires activation before setting an inactive hotel as default', () => {
    const component = fixture.componentInstance;
    const inactiveHotel = component.hotels()[2];

    component.setDefault(inactiveHotel);

    expect(setDefaultHotel).not.toHaveBeenCalled();
    expect(component.error()).toContain('Activate hotel before setting as default');
  });

  it('confirms before setting another active hotel as default', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const component = fixture.componentInstance;
    const activeHotel = component.hotels()[1];

    component.setDefault(activeHotel);

    expect(window.confirm).toHaveBeenCalledWith(expect.stringContaining('This will clear the previous default hotel'));
    expect(setDefaultHotel).toHaveBeenCalledWith(activeHotel.hotelId);
    expect(component.success()).toBe('Default hotel updated.');
  });

  it('keeps only the clicked row busy while a lifecycle action is pending', () => {
    const pending = new Subject<void>();
    inactivateHotel.mockReturnValueOnce(pending.asObservable());
    const component = fixture.componentInstance;
    component.hotels.set([hotel({ hotelId: 'solo', isDefaultHotel: true })]);
    const [onlyHotel] = component.hotels();

    component.toggleStatus(onlyHotel);

    expect(component.isRowBusy(onlyHotel)).toBe(true);
    pending.next();
    pending.complete();
    expect(component.isRowBusy(onlyHotel)).toBe(false);
  });
});

function hotels(): HotelPropertyListItem[] {
  return [
    hotel({ hotelId: 'hotel-default', hotelCode: 'DEF', hotelName: 'Default Hotel', isDefaultHotel: true }),
    hotel({ hotelId: 'hotel-active', hotelCode: 'ACT', hotelName: 'Active Hotel' }),
    hotel({ hotelId: 'hotel-inactive', hotelCode: 'INA', hotelName: 'Inactive Hotel', status: 'Inactive' }),
  ];
}

function hotel(overrides: Partial<HotelPropertyListItem>): HotelPropertyListItem {
  return {
    hotelId: 'hotel-1',
    hotelCode: 'HTL',
    hotelName: 'Atithi Grand',
    propertyType: 'Hotel',
    starRating: 4,
    city: 'Pune',
    primaryPhone: '9999999999',
    primaryEmail: 'frontdesk@example.com',
    defaultCurrencyCode: 'INR',
    status: 'Active',
    isDefaultHotel: false,
    createdOnUtc: '2026-01-01T00:00:00Z',
    ...overrides,
  };
}
