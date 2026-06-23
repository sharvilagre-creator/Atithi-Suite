import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../core/services/reports-dashboard.service';
import { TranslationService } from '../../core/services/translation.service';
import { ReportsDashboardPageComponent } from './dashboard-page.component';

class FakeTranslationService {
  private readonly labels: Record<string, string> = {
    'reports.dashboard.bookingSources': 'Booking Sources',
    'reports.dashboard.occupancyTrend': 'Occupancy Trend',
    'reports.dashboard.paymentSplit': 'Payment Split',
    'reports.dashboard.revenueTrend': 'Revenue Trend',
    'reports.dashboard.roomTypePerformance': 'Room Type Performance',
    'reports.dashboard.roomType': 'Room Type',
    'reports.dashboard.sold': 'Sold',
    'reports.dashboard.revenue': 'Revenue',
    'reports.dashboard.adr': 'ADR',
    'reports.dashboard.revPar': 'RevPAR',
    'reports.filters.groupBy': 'Group By',
    'reports.groupBy.day': 'Day',
    'reports.groupBy.week': 'Week',
    'reports.groupBy.month': 'Month',
    'reports.filters.overlayType': 'Demand Overlay',
    'reports.filters.demandLevel': 'Demand Level',
    'reports.filters.allDemandDates': 'All demand dates',
    'reports.filters.allDemandLevels': 'All demand levels',
    'reports.dashboard.demandWarnings': 'Demand warnings',
    'reports.dashboard.availableRooms': '{available}/{total} rooms',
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

describe('ReportsDashboardPageComponent', () => {
  it('renders front desk KPI cards and operational panels', async () => {
    const { fixture, api } = await createFixture('front-desk');

    expect(api.frontDeskDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ businessDate: expect.any(String) }));
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Front Desk Dashboard');
    expect(text).toContain('Arrivals');
    expect(text).toContain('Today Arrivals');
    expect(text).toContain('BK-1001');
    expect(text).toContain('Dirty Rooms');
  });

  it('renders management KPI, trend, source, and room-type sections', async () => {
    const { fixture, api } = await createFixture('management');

    expect(api.managementDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ fromDate: expect.any(String), toDate: expect.any(String) }));
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Management Dashboard');
    expect(text).toContain('Revenue Trend');
    expect(text).toContain('Occupancy Trend');
    expect(text).toContain('Demand Overlay');
    expect(text).toContain('Independence Day: low inventory');
    expect(text).toContain('1/12 rooms');
    expect(text).toContain('OTA');
    expect(text).toContain('Deluxe');
    const table = fixture.nativeElement.querySelector('table.reports-dashboard-grid') as HTMLTableElement;
    expect(table.classList.contains('pms-table')).toBe(true);
    expect(fixture.nativeElement.querySelector('.scroll-columns .worksheet-title')?.textContent).toContain('Room Type Performance');
  });

  it('renders revenue dashboard group-by controls and payment split', async () => {
    const { fixture, api } = await createFixture('revenue');

    expect(api.revenueDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ groupBy: 'day' }));
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Revenue Dashboard');
    expect(text).toContain('Group By');
    expect(text).toContain('Payment Split');
    expect(text).toContain('UPI');
  });

  it('uses route data for static management and revenue dashboard routes', async () => {
    const management = await createFixture(null, 'management');
    expect(management.api.managementDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ fromDate: expect.any(String) }));
    expect(management.fixture.nativeElement.textContent).toContain('Management Dashboard');

    const revenue = await createFixture(null, 'revenue');
    expect(revenue.api.revenueDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ groupBy: 'day' }));
    expect(revenue.fixture.nativeElement.textContent).toContain('Revenue Dashboard');
  });

  it('passes demand-calendar filters when refreshing range dashboards', async () => {
    const { fixture, api } = await createFixture('management');

    api.managementDashboard.mockClear();
    fixture.componentInstance.overlayType = 'Holiday';
    fixture.componentInstance.demandLevel = 'High';
    fixture.componentInstance.load();
    fixture.detectChanges();

    expect(api.managementDashboard).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      overlayType: 'Holiday',
      demandLevel: 'High',
    }));
  });

  it('renders housekeeping and maintenance summary cards', async () => {
    const housekeeping = await createFixture('housekeeping');
    expect(housekeeping.api.housekeepingSummary).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ businessDate: expect.any(String) }));
    expect(housekeeping.fixture.nativeElement.textContent).toContain('Failed Inspections');

    const maintenance = await createFixture('maintenance');
    expect(maintenance.api.maintenanceSummary).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ businessDate: expect.any(String) }));
    expect(maintenance.fixture.nativeElement.textContent).toContain('Avg Resolution');
  });
});

async function createFixture(dashboardType: string | null, dataDashboardType?: string): Promise<{
  fixture: ComponentFixture<ReportsDashboardPageComponent>;
  api: ReturnType<typeof reportsDashboardService>;
}> {
  TestBed.resetTestingModule();
  const api = reportsDashboardService();

  await TestBed.configureTestingModule({
    imports: [ReportsDashboardPageComponent],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: {
          paramMap: of(convertToParamMap(dashboardType ? { dashboardType } : {})),
          data: of(dataDashboardType ? { dashboardType: dataDashboardType } : {}),
        },
      },
      { provide: RateInventoryService, useValue: rateInventoryService() },
      { provide: ReportsDashboardService, useValue: api },
      { provide: TranslationService, useClass: FakeTranslationService },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(ReportsDashboardPageComponent);
  fixture.detectChanges();
  return { fixture, api };
}

function rateInventoryService() {
  return {
    listHotels: vi.fn(() => of([{ id: 'hotel-1', code: 'HTL', name: 'Atithi Grand Pune', status: 'Active' }])),
  };
}

function reportsDashboardService() {
  return {
    frontDeskDashboard: vi.fn(() => of(frontDeskDashboard())),
    managementDashboard: vi.fn(() => of(managementDashboard())),
    revenueDashboard: vi.fn(() => of(revenueDashboard())),
    housekeepingSummary: vi.fn(() => of(housekeepingSummary())),
    maintenanceSummary: vi.fn(() => of(maintenanceSummary())),
  };
}

function frontDeskDashboard() {
  return {
    hotelId: 'hotel-1',
    businessDate: '2026-05-15',
    summary: {
      arrivals: 3,
      departures: 2,
      inHouseGuests: 12,
      pendingCheckIns: 1,
      pendingCheckouts: 1,
      unassignedRooms: 1,
      balanceDueBookings: 2,
      noShowPending: 1,
      availableRooms: 10,
      balanceDueAmount: 15000,
    },
    arrivals: [{ entityId: 'booking-1', primaryText: 'BK-1001', secondaryText: 'Asha Patel', status: 'Confirmed' }],
    departures: [],
    inHouseGuests: [],
    dirtyRooms: [{ entityId: 'room-1', primaryText: 'Room 101', status: 'Dirty' }],
    pendingPayments: [],
    maintenanceAlerts: [],
  };
}

function managementDashboard() {
  return {
    hotelId: 'hotel-1',
    fromDate: '2026-05-01',
    toDate: '2026-05-31',
    summary: {
      totalBookings: 20,
      confirmedBookings: 10,
      checkedInBookings: 5,
      checkedOutBookings: 3,
      cancelledBookings: 1,
      noShowBookings: 1,
      occupancyPercentage: 75,
      roomRevenue: 200000,
      extraRevenue: 25000,
      totalRevenue: 225000,
      paidAmount: 180000,
      balanceAmount: 45000,
      averageDailyRate: 4000,
      revenuePerAvailableRoom: 3000,
    },
    revenueTrend: [{ businessDate: '2026-05-01', label: '01 May', roomRevenue: 10000, extraRevenue: 1000, taxAmount: 500, totalRevenue: 11500 }],
    occupancyTrend: [{ businessDate: '2026-05-01', label: '01 May', totalRooms: 20, bookedRooms: 15, blockedRooms: 0, availableRooms: 20, occupancyPercentage: 75 }],
    bookingSourceBreakdown: [{ bookingSourceName: 'OTA', bookingCount: 6, revenueAmount: 60000 }],
    roomTypePerformance: [{ roomTypeId: 'room-type-1', roomTypeName: 'Deluxe', roomsSold: 8, roomRevenue: 64000, occupancyPercentage: 80, averageDailyRate: 8000, revenuePerAvailableRoom: 6400 }],
    demandWarnings: [{
      date: '2026-05-01',
      warningType: 'LowInventory',
      title: 'Independence Day: low inventory',
      message: 'Available rooms are below the high-demand threshold.',
      demandLevel: 'High',
      overlayType: 'Holiday',
      availableRooms: 1,
      totalRooms: 12,
    }],
  };
}

function revenueDashboard() {
  return {
    hotelId: 'hotel-1',
    fromDate: '2026-05-01',
    toDate: '2026-05-31',
    groupBy: 'day',
    summary: {
      roomRevenue: 200000,
      extraRevenue: 25000,
      invoiceRevenue: 225000,
      taxAmount: 18000,
      paymentCollection: 180000,
      refundAmount: 5000,
      outstandingBalance: 45000,
    },
    revenueTrend: [{ businessDate: '2026-05-01', label: '01 May', roomRevenue: 10000, extraRevenue: 1000, taxAmount: 500, totalRevenue: 11500 }],
    paymentMethodSplit: [{ paymentMethodName: 'UPI', paymentMode: 'Online', amount: 90000, paymentCount: 12 }],
    demandWarnings: [],
  };
}

function housekeepingSummary() {
  return {
    hotelId: 'hotel-1',
    businessDate: '2026-05-15',
    dirtyRooms: 4,
    inCleaningRooms: 2,
    cleanRooms: 12,
    inspectedRooms: 10,
    pendingTasks: 3,
    assignedTasks: 4,
    completedTasks: 7,
    failedInspections: 1,
  };
}

function maintenanceSummary() {
  return {
    hotelId: 'hotel-1',
    businessDate: '2026-05-15',
    openRequests: 3,
    assignedRequests: 2,
    inProgressRequests: 1,
    completedRequests: 8,
    urgentRequests: 1,
    outOfServiceRooms: 1,
    outOfOrderRooms: 1,
    averageResolutionHours: 5,
  };
}
