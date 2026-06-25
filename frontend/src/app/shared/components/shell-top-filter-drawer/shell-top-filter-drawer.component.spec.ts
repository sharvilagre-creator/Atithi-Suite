import { TestBed } from '@angular/core/testing';
import { AuthService } from '../../../core/auth/auth.service';
import { HotelScopePreferenceService } from '../../../core/services/hotel-scope-preference.service';
import { ShellTopFilterDrawerComponent } from './shell-top-filter-drawer.component';
import { ShellTopFilterDrawerService } from './shell-top-filter-drawer.service';

describe('ShellTopFilterDrawerComponent', () => {
  afterEach(() => {
    localStorage.clear();
  });

  it('renders screen registered fields and applies dynamic values', async () => {
    const auth = { setSelectedHotelContext: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: auth }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    const apply = vi.fn();
    service.register({
      screenId: 'booking-planner',
      title: 'Booking Planner Filters',
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: [
            { label: 'Select Hotel', value: '' },
            { label: 'Sunshine Grand Hotel', value: 'hotel-1' },
          ],
          defaultValue: 'hotel-1',
        },
        {
          id: 'search',
          label: 'Search',
          type: 'search',
          placeholder: 'Booking, guest, mobile',
        },
      ],
      apply,
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const fields = fixture.nativeElement.querySelectorAll('.top-filter-drawer__field');
    const hotel = fixture.nativeElement.querySelector('#top-filter-drawer-hotelId') as HTMLSelectElement;

    expect(fixture.nativeElement.textContent).toContain('Booking Planner Filters');
    expect(fields).toHaveLength(2);
    expect(hotel.value).toBe('hotel-1');
    expect(auth.setSelectedHotelContext).toHaveBeenCalledWith('hotel-1', 'Sunshine Grand Hotel');

    hotel.value = '';
    hotel.dispatchEvent(new Event('change'));
    fixture.componentInstance.applyFilters();

    expect(apply).toHaveBeenCalledWith({ hotelId: '', search: '' });
  });

  it('hides the drawer trigger when a screen registers no filters', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: { setSelectedHotelContext: vi.fn() } }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    service.register({
      screenId: 'walk-in-booking',
      title: 'Walk-in Booking Filters',
      fields: [],
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#top-filter-drawer')).toBeNull();
    expect(fixture.nativeElement.querySelector('.top-filter-drawer__tab')).toBeNull();
  });

  it('closes the drawer state when the active screen changes to no filters', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: { setSelectedHotelContext: vi.fn() } }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    service.register({
      screenId: 'booking-planner',
      title: 'Booking Planner Filters',
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: [{ label: 'Sunshine Grand Hotel', value: 'hotel-1' }],
          defaultValue: 'hotel-1',
        },
      ],
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();
    fixture.componentInstance.toggleDrawer();
    expect(fixture.componentInstance.open()).toBe(true);

    service.update({
      screenId: 'walk-in-booking',
      title: 'Walk-in Booking Filters',
      fields: [],
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#top-filter-drawer')).toBeNull();
    expect(fixture.componentInstance.open()).toBe(false);
  });

  it('applies filters when the drawer is closed from the filter tab', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: { setSelectedHotelContext: vi.fn() } }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    const apply = vi.fn();
    service.register({
      screenId: 'booking-report',
      fields: [
        {
          id: 'bookingStatus',
          label: 'Booking Status',
          type: 'select',
          options: [
            { label: 'All', value: '' },
            { label: 'Confirmed', value: 'Confirmed' },
          ],
        },
      ],
      apply,
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    fixture.componentInstance.toggleDrawer();
    service.setFilter('bookingStatus', 'Confirmed');
    fixture.componentInstance.toggleDrawer();

    expect(apply).toHaveBeenCalledWith({ bookingStatus: 'Confirmed' });
    expect(fixture.componentInstance.open()).toBe(false);
  });

  it('shows applied filter count and active state only after filters are applied', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: { setSelectedHotelContext: vi.fn() } }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    const apply = vi.fn();
    service.register({
      screenId: 'booking-report',
      fields: [
        {
          id: 'bookingStatus',
          label: 'Booking Status',
          type: 'select',
          options: [
            { label: 'All', value: '' },
            { label: 'Confirmed', value: 'Confirmed' },
          ],
        },
      ],
      apply,
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    let badge = fixture.nativeElement.querySelector('.top-filter-drawer__badge') as HTMLElement | null;
    let tab = fixture.nativeElement.querySelector('.top-filter-drawer__tab') as HTMLButtonElement;
    expect(badge).toBeNull();
    expect(tab.classList.contains('top-filter-drawer__tab--active')).toBe(false);

    service.setFilter('bookingStatus', 'Confirmed');
    fixture.detectChanges();

    badge = fixture.nativeElement.querySelector('.top-filter-drawer__badge') as HTMLElement | null;
    tab = fixture.nativeElement.querySelector('.top-filter-drawer__tab') as HTMLButtonElement;
    expect(badge).toBeNull();
    expect(tab.classList.contains('top-filter-drawer__tab--active')).toBe(false);

    fixture.componentInstance.applyFilters();
    fixture.detectChanges();

    badge = fixture.nativeElement.querySelector('.top-filter-drawer__badge') as HTMLElement | null;
    tab = fixture.nativeElement.querySelector('.top-filter-drawer__tab') as HTMLButtonElement;
    expect(apply).toHaveBeenCalledWith({ bookingStatus: 'Confirmed' });
    expect(badge?.textContent?.trim()).toBe('1');
    expect(tab.classList.contains('top-filter-drawer__tab--active')).toBe(true);
  });

  it('shows the hotel filter as active across the shell when a hotel is already selected', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: { setSelectedHotelContext: vi.fn() } }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    service.register({
      screenId: 'front-office-bookings',
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: [
            { label: 'Select Hotel', value: '' },
            { label: 'Sai Dwarka Ashirwad', value: 'hotel-1' },
          ],
          defaultValue: 'hotel-1',
          countAsActive: false,
        },
        {
          id: 'businessDate',
          label: 'Business Date',
          type: 'date',
          defaultValue: '2026-06-25',
          countAsActive: false,
        },
      ],
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    const badge = fixture.nativeElement.querySelector('.top-filter-drawer__badge') as HTMLElement | null;
    const tab = fixture.nativeElement.querySelector('.top-filter-drawer__tab') as HTMLButtonElement;

    expect(badge?.textContent?.trim()).toBe('1');
    expect(tab.classList.contains('top-filter-drawer__tab--active')).toBe(true);
  });

  it('repairs mojibake filter option labels before rendering', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: { setSelectedHotelContext: vi.fn() } }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    service.register({
      screenId: 'booking-report',
      title: 'Booking Report Filters',
      fields: [
        {
          id: 'roomTypeId',
          label: '\u0916\u094b\u0932\u0940 \u092a\u094d\u0930\u0915\u093e\u0930',
          type: 'select',
          options: [
            { label: '--', value: '' },
            {
              label: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8\u0020\u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae',
              value: 'room-type-1',
            },
          ],
        },
      ],
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    const roomType = fixture.nativeElement.querySelector('#top-filter-drawer-roomTypeId') as HTMLSelectElement;
    expect(Array.from(roomType.options).map(option => option.textContent?.trim())).toEqual([
      '--',
      '\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e',
    ]);
  });

  it('applies filters and closes when clicking outside the open drawer', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: { setSelectedHotelContext: vi.fn() } }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    const apply = vi.fn();
    service.register({
      screenId: 'booking-report',
      fields: [
        {
          id: 'paymentStatus',
          label: 'Payment Status',
          type: 'select',
          options: [
            { label: 'All', value: '' },
            { label: 'Paid', value: 'Paid' },
          ],
        },
      ],
      apply,
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    fixture.componentInstance.toggleDrawer();
    service.setFilter('paymentStatus', 'Paid');
    document.body.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    fixture.detectChanges();

    expect(apply).toHaveBeenCalledWith({ paymentStatus: 'Paid' });
    expect(fixture.componentInstance.open()).toBe(false);
  });

  it('syncs the top header hotel context when the hotel filter selection changes', async () => {
    const auth = { setSelectedHotelContext: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: auth }],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    service.register({
      screenId: 'front-office-bookings',
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: [
            { label: 'Select Hotel', value: '' },
            { label: 'Sai Dwarka Ashirwad', value: 'hotel-1' },
            { label: 'Blue Harbor Residency', value: 'hotel-2' },
          ],
          defaultValue: 'hotel-1',
        },
      ],
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const hotel = fixture.nativeElement.querySelector('#top-filter-drawer-hotelId') as HTMLSelectElement;
    hotel.value = 'hotel-2';
    hotel.dispatchEvent(new Event('change'));

    expect(auth.setSelectedHotelContext).toHaveBeenLastCalledWith('hotel-2', 'Blue Harbor Residency');
  });

  it('limits hotel filters to the saved default hotel scope', async () => {
    localStorage.clear();
    const auth = { setSelectedHotelContext: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: auth }],
    }).compileComponents();

    const hotelScope = TestBed.inject(HotelScopePreferenceService);
    hotelScope.setScope(['hotel-2'], [
      { hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', isPrimaryHotel: true, canAccessHotel: true },
      { hotelId: 'hotel-2', hotelName: 'Blue Harbor Residency', isPrimaryHotel: false, canAccessHotel: true },
    ]);

    const service = TestBed.inject(ShellTopFilterDrawerService);
    service.register({
      screenId: 'front-office-bookings',
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: [
            { label: 'Select Hotel', value: '' },
            { label: 'Sai Dwarka Ashirwad', value: 'hotel-1' },
            { label: 'Blue Harbor Residency', value: 'hotel-2' },
          ],
          defaultValue: 'hotel-1',
        },
      ],
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    const hotel = fixture.nativeElement.querySelector('#top-filter-drawer-hotelId') as HTMLSelectElement;
    expect(Array.from(hotel.options).map(option => option.value)).toEqual(['', 'hotel-2']);
    expect(service.values()['hotelId']).toBe('hotel-2');
    expect(auth.setSelectedHotelContext).toHaveBeenCalledWith('hotel-2', 'Blue Harbor Residency');
  });

  it('limits hotel filters to assigned hotels when no default hotel is selected', async () => {
    const auth = { setSelectedHotelContext: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
      providers: [{ provide: AuthService, useValue: auth }],
    }).compileComponents();

    const hotelScope = TestBed.inject(HotelScopePreferenceService);
    hotelScope.setScope([], [
      { hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', isPrimaryHotel: true, canAccessHotel: true },
      { hotelId: 'hotel-2', hotelName: 'Blue Harbor Residency', isPrimaryHotel: false, canAccessHotel: true },
    ]);

    const service = TestBed.inject(ShellTopFilterDrawerService);
    service.register({
      screenId: 'front-office-bookings',
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: [
            { label: 'Select Hotel', value: '' },
            { label: 'Sai Dwarka Ashirwad', value: 'hotel-1' },
            { label: 'Blue Harbor Residency', value: 'hotel-2' },
            { label: 'Unassigned Hotel', value: 'hotel-3' },
          ],
          defaultValue: 'hotel-3',
        },
      ],
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();

    const hotel = fixture.nativeElement.querySelector('#top-filter-drawer-hotelId') as HTMLSelectElement;
    expect(Array.from(hotel.options).map(option => option.value)).toEqual(['', 'hotel-1', 'hotel-2']);
    expect(service.values()['hotelId']).toBe('');
    expect(auth.setSelectedHotelContext).not.toHaveBeenCalled();
  });
});
