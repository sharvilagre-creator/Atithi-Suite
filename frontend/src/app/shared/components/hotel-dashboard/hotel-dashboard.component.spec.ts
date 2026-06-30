import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { LanguageService } from '../../../core/services/language.service';
import { HotelScopePreferenceService } from '../../../core/services/hotel-scope-preference.service';
import { RateInventoryService } from '../../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../../core/services/reports-dashboard.service';
import { TranslationService } from '../../../core/services/translation.service';
import { HotelDashboardComponent } from './hotel-dashboard.component';
import { ShellTopFilterDrawerService } from '../shell-top-filter-drawer/shell-top-filter-drawer.service';

describe('HotelDashboardComponent', () => {
  it('loads live dashboard metrics and renders chart sections', async () => {
    const api = reportsDashboardService();
    const { fixture } = await createFixture(api);

    expect(api.managementDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ fromDate: expect.any(String), toDate: expect.any(String) }));
    expect(api.frontDeskDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ businessDate: expect.any(String) }));
    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({ hotelId: 'hotel-1', pageSize: 8 }));

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Dashboard');
    expect(text).toContain('Sunshine Grand Hotel');
    expect(text).toContain('New Bookings');
    expect(text).toContain('12');
    expect(text).toContain('Room Status');
    expect(text).toContain('Revenue');
    expect(text).toContain('Booking by Source');
    expect(text).toContain('BK0001');
    expect(text).toContain('Sharvil Agre');
    expect(fixture.nativeElement.querySelector('svg.revenue-chart')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.donut')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.dashboard-search')).toBeNull();
    expect(fixture.nativeElement.querySelector('.dashboard-refresh-button')).toBeTruthy();

    const metricLinks = Array.from(fixture.nativeElement.querySelectorAll('.metric-card')) as HTMLAnchorElement[];
    expect(metricLinks.map(link => link.getAttribute('href'))).toEqual([
      '/admin/reports/booking-report',
      '/admin/reports/arrival-report',
      '/admin/reports/departure-report',
      '/admin/reports/invoice-report',
    ]);
  });

  it('filters the booking list by search text', async () => {
    const api = reportsDashboardService();
    const { fixture } = await createFixture(api);
    const component = fixture.componentInstance;

    component.searchText = 'missing guest';
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No bookings match the selected search or status.');
  });

  it('moves the hotel selector into the top shell drawer', async () => {
    const api = reportsDashboardService();
    const { fixture, auth } = await createFixture(api, [
      { id: 'hotel-1', code: 'SGH', name: 'Sunshine Grand Hotel', status: 'Active' },
      { id: 'hotel-2', code: 'BHR', name: 'Blue Harbor Residency', status: 'Active' },
    ], 'hotel-1');

    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('.dashboard-actions .dashboard-select')).toBeNull();
    expect(shellFilters.fields().map(field => field.id)).toEqual(['hotelId']);
    expect(shellFilters.values()['hotelId']).toBe('hotel-1');

    shellFilters.setFilter('hotelId', 'hotel-2');
    shellFilters.applyFilters();

    expect(fixture.componentInstance.hotelId).toBe('hotel-2');
    expect(api.managementDashboard).toHaveBeenLastCalledWith('hotel-2', expect.objectContaining({ fromDate: expect.any(String), toDate: expect.any(String) }));
    expect(auth.setSelectedHotelContext).toHaveBeenLastCalledWith('hotel-2', 'Blue Harbor Residency');
  });

  it('loads initial dashboard data with the scoped hotel before the drawer is opened', async () => {
    const api = reportsDashboardService();
    const hotels = [
      { id: 'hotel-1', code: 'SGH', name: 'Sunshine Grand Hotel', status: 'Active' },
      { id: 'hotel-2', code: 'BHR', name: 'Blue Harbor Residency', status: 'Active' },
    ];
    const { fixture, auth } = await createFixture(api, hotels, 'hotel-1', ['hotel-2']);
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.componentInstance.hotelId).toBe('hotel-2');
    expect(shellFilters.values()['hotelId']).toBe('hotel-2');
    expect(api.managementDashboard).toHaveBeenCalledWith('hotel-2', expect.objectContaining({ fromDate: expect.any(String), toDate: expect.any(String) }));
    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({ hotelId: 'hotel-2', pageSize: 8 }));
    expect(auth.setSelectedHotelContext).toHaveBeenCalledWith('hotel-2', 'Blue Harbor Residency');
  });

  it('repairs mojibake dashboard source and booking labels at render time', async () => {
    const api = reportsDashboardService();
    api.managementDashboard.mockReturnValueOnce(of({
      hotelId: 'hotel-1',
      fromDate: '2026-05-01',
      toDate: '2026-05-15',
      summary: {
        totalBookings: 12,
        confirmedBookings: 7,
        checkedInBookings: 3,
        checkedOutBookings: 2,
        cancelledBookings: 1,
        noShowBookings: 0,
        occupancyPercentage: 65,
        roomRevenue: 100000,
        extraRevenue: 12000,
        totalRevenue: 112000,
        paidAmount: 89000,
        balanceAmount: 23000,
        averageDailyRate: 4500,
        revenuePerAvailableRoom: 2900,
      },
      revenueTrend: [
        { businessDate: '2026-05-13', label: '13 May', roomRevenue: 10000, extraRevenue: 1000, taxAmount: 500, totalRevenue: 11500 },
      ],
      occupancyTrend: [
        { businessDate: '2026-05-13', label: '13 May', totalRooms: 20, bookedRooms: 11, blockedRooms: 1, availableRooms: 8, occupancyPercentage: 55 },
      ],
      bookingSourceBreakdown: [
        {
          bookingSourceName: '\u00e0\u00a4\u00ab\u00e0\u00a5\u008d\u00e0\u00a4\u00b0\u00e0\u00a4\u0082\u00e0\u00a4\u009f\u0020\u00e0\u00a4\u00a1\u00e0\u00a5\u0087\u00e0\u00a4\u00b8\u00e0\u00a5\u008d\u00e0\u00a4\u0095',
          bookingCount: 8,
          revenueAmount: 72000,
        },
      ],
      roomTypePerformance: [],
    }));
    api.report.mockReturnValueOnce(of({
      reportCode: 'booking-report',
      reportName: 'Booking Report',
      reportCategory: 'Reservation',
      summary: { totalRecords: 1, totalAmount: 6160, totalPaid: 6160, totalBalance: 0 },
      columns: [],
      rows: [
        {
          bookingNumber: 'BK0001',
          guestName: 'Sharvil Agre',
          roomType: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae',
          roomNumber: '102',
          nights: 1,
          checkInDate: '2026-05-15',
          checkoutDate: '2026-05-16',
          bookingStatus: 'CheckedIn',
        },
      ],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 8,
      sortBy: '',
      sortDirection: 'desc',
    }));

    const { fixture } = await createFixture(api);
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('\u092b\u094d\u0930\u0902\u091f \u0921\u0947\u0938\u094d\u0915');
    expect(text).toContain('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
  });
});

async function createFixture(
  api: ReturnType<typeof reportsDashboardService>,
  hotels = [{ id: 'hotel-1', code: 'SGH', name: 'Sunshine Grand Hotel', status: 'Active' }],
  selectedHotelId = 'hotel-1',
  scopedHotelIds: readonly string[] = []
): Promise<{
  fixture: ComponentFixture<HotelDashboardComponent>;
  auth: { currentUser: ReturnType<typeof vi.fn>; setSelectedHotelContext: ReturnType<typeof vi.fn> };
}> {
  TestBed.resetTestingModule();
  const auth = {
    currentUser: vi.fn(() => ({
      selectedHotelId,
      selectedHotelName: hotels.find(hotel => hotel.id === selectedHotelId)?.name ?? '',
      hotels: hotels.map(hotel => ({
        hotelId: hotel.id,
        hotelName: hotel.name,
        isPrimaryHotel: hotel.id === selectedHotelId,
        canAccessHotel: true,
      })),
    })),
    setSelectedHotelContext: vi.fn(),
  };

  await TestBed.configureTestingModule({
    imports: [HotelDashboardComponent],
    providers: [
      provideRouter([]),
      { provide: AuthService, useValue: auth },
      {
        provide: RateInventoryService,
        useValue: {
          listHotels: vi.fn(() => of(hotels)),
        },
      },
      {
        provide: LanguageService,
        useValue: {
          currentLanguage: 'en-IN',
        },
      },
      {
        provide: TranslationService,
        useValue: {
          activeLanguage: () => 'en-IN',
          translateOrDefault: (_key: string, fallback: string, params?: Record<string, string | number>) =>
            params
              ? Object.entries(params).reduce((message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)), fallback)
              : fallback,
        },
      },
      { provide: ReportsDashboardService, useValue: api },
    ],
  }).compileComponents();

  const hotelScope = TestBed.inject(HotelScopePreferenceService);
  hotelScope.clearScope();
  if (scopedHotelIds.length) {
    hotelScope.setScope(scopedHotelIds, hotels.map(hotel => ({
      hotelId: hotel.id,
      hotelName: hotel.name,
      canAccessHotel: true,
    })));
  }

  const fixture = TestBed.createComponent(HotelDashboardComponent);
  fixture.detectChanges();
  return { fixture, auth };
}

function reportsDashboardService() {
  return {
    managementDashboard: vi.fn(() => of({
      hotelId: 'hotel-1',
      fromDate: '2026-05-01',
      toDate: '2026-05-15',
      summary: {
        totalBookings: 12,
        confirmedBookings: 7,
        checkedInBookings: 3,
        checkedOutBookings: 2,
        cancelledBookings: 1,
        noShowBookings: 0,
        occupancyPercentage: 65,
        roomRevenue: 100000,
        extraRevenue: 12000,
        totalRevenue: 112000,
        paidAmount: 89000,
        balanceAmount: 23000,
        averageDailyRate: 4500,
        revenuePerAvailableRoom: 2900,
      },
      revenueTrend: [
        { businessDate: '2026-05-13', label: '13 May', roomRevenue: 10000, extraRevenue: 1000, taxAmount: 500, totalRevenue: 11500 },
        { businessDate: '2026-05-14', label: '14 May', roomRevenue: 15000, extraRevenue: 1200, taxAmount: 700, totalRevenue: 16900 },
      ],
      occupancyTrend: [
        { businessDate: '2026-05-13', label: '13 May', totalRooms: 20, bookedRooms: 11, blockedRooms: 1, availableRooms: 8, occupancyPercentage: 55 },
        { businessDate: '2026-05-14', label: '14 May', totalRooms: 20, bookedRooms: 14, blockedRooms: 2, availableRooms: 4, occupancyPercentage: 70 },
      ],
      bookingSourceBreakdown: [
        { bookingSourceName: 'Front Desk', bookingCount: 8, revenueAmount: 72000 },
        { bookingSourceName: 'OTA', bookingCount: 4, revenueAmount: 40000 },
      ],
      roomTypePerformance: [],
    })),
    frontDeskDashboard: vi.fn(() => of({
      hotelId: 'hotel-1',
      businessDate: '2026-05-15',
      summary: {
        arrivals: 4,
        departures: 2,
        inHouseGuests: 6,
        pendingCheckIns: 1,
        pendingCheckouts: 1,
        unassignedRooms: 0,
        balanceDueBookings: 2,
        noShowPending: 0,
        availableRooms: 9,
        balanceDueAmount: 23000,
      },
      arrivals: [{ entityId: 'booking-1', primaryText: 'BK0001', secondaryText: 'Sharvil Agre', status: 'Confirmed' }],
      departures: [],
      inHouseGuests: [],
      dirtyRooms: [{ entityId: 'room-1', primaryText: 'Room 102', status: 'Dirty' }],
      pendingPayments: [],
      maintenanceAlerts: [],
    })),
    revenueDashboard: vi.fn(() => of({
      hotelId: 'hotel-1',
      fromDate: '2026-05-01',
      toDate: '2026-05-15',
      groupBy: 'day',
      summary: {
        roomRevenue: 100000,
        extraRevenue: 12000,
        invoiceRevenue: 112000,
        taxAmount: 18000,
        paymentCollection: 89000,
        refundAmount: 0,
        outstandingBalance: 23000,
      },
      revenueTrend: [
        { businessDate: '2026-05-13', label: '13 May', roomRevenue: 10000, extraRevenue: 1000, taxAmount: 500, totalRevenue: 11500 },
        { businessDate: '2026-05-14', label: '14 May', roomRevenue: 15000, extraRevenue: 1200, taxAmount: 700, totalRevenue: 16900 },
      ],
      paymentMethodSplit: [],
    })),
    housekeepingSummary: vi.fn(() => of({
      hotelId: 'hotel-1',
      businessDate: '2026-05-15',
      dirtyRooms: 2,
      inCleaningRooms: 1,
      cleanRooms: 8,
      inspectedRooms: 7,
      pendingTasks: 3,
      assignedTasks: 4,
      completedTasks: 5,
      failedInspections: 0,
    })),
    maintenanceSummary: vi.fn(() => of({
      hotelId: 'hotel-1',
      businessDate: '2026-05-15',
      openRequests: 1,
      assignedRequests: 1,
      inProgressRequests: 0,
      completedRequests: 3,
      urgentRequests: 1,
      outOfServiceRooms: 0,
      outOfOrderRooms: 1,
      averageResolutionHours: 3,
    })),
    report: vi.fn(() => of({
      reportCode: 'booking-report',
      reportName: 'Booking Report',
      reportCategory: 'Reservation',
      summary: { totalRecords: 1, totalAmount: 6160, totalPaid: 6160, totalBalance: 0 },
      columns: [],
      rows: [
        {
          bookingNumber: 'BK0001',
          guestName: 'Sharvil Agre',
          roomType: 'Deluxe Room',
          roomNumber: '102',
          nights: 1,
          checkInDate: '2026-05-15',
          checkoutDate: '2026-05-16',
          bookingStatus: 'CheckedIn',
        },
      ],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 8,
      sortBy: '',
      sortDirection: 'desc',
    })),
  };
}
