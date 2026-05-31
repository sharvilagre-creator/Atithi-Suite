import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ReportsDashboardService } from './reports-dashboard.service';

describe('ReportsDashboardService', () => {
  let service: ReportsDashboardService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ReportsDashboardService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses dashboard routes with trimmed date and group parameters', () => {
    service.frontDeskDashboard('hotel-1', { businessDate: ' 2026-05-15 ' }).subscribe();
    service.managementDashboard('hotel-1', { fromDate: '2026-05-01', toDate: '2026-05-31', overlayType: ' Holiday ', demandLevel: 'High' }).subscribe();
    service.revenueDashboard('hotel-1', { fromDate: '2026-05-01', toDate: '2026-05-31', groupBy: ' week ', overlayType: 'Season' }).subscribe();
    service.housekeepingSummary('hotel-1', { businessDate: '2026-05-15' }).subscribe();
    service.maintenanceSummary('hotel-1', { businessDate: '2026-05-15' }).subscribe();

    expectGet('/api/v1/hotels/hotel-1/dashboard/front-desk', 'businessDate', '2026-05-15');
    expectGet('/api/v1/hotels/hotel-1/dashboard/management', 'fromDate', '2026-05-01');
    expectGet('/api/v1/hotels/hotel-1/dashboard/revenue', 'groupBy', 'week');
    expectGet('/api/v1/hotels/hotel-1/dashboard/housekeeping-summary', 'businessDate', '2026-05-15');
    expectGet('/api/v1/hotels/hotel-1/dashboard/maintenance-summary', 'businessDate', '2026-05-15');
  });

  it('uses report metadata and execution routes with server-side filters', () => {
    service.definitions({ category: ' Reservation ', activeOnly: true }).subscribe();
    service.report('booking-report', {
      hotelId: 'hotel-1',
      fromDate: '2026-05-01',
      toDate: '2026-05-31',
      bookingStatus: ' Confirmed ',
      paymentStatus: 'Paid',
      overlayType: 'Holiday',
      demandLevel: 'High',
      searchText: ' BK-1001 ',
      pageNumber: 2,
      pageSize: 50,
      sortBy: 'guestName',
      sortDirection: 'desc',
    }).subscribe();

    const definitions = http.expectOne(req =>
      req.url === '/api/v1/reports/definitions' &&
      req.params.get('category') === 'Reservation' &&
      req.params.get('activeOnly') === 'true'
    );
    expect(definitions.request.method).toBe('GET');
    definitions.flush([]);

    const report = http.expectOne(req =>
      req.url === '/api/v1/reports/booking-report' &&
      req.params.get('hotelId') === 'hotel-1' &&
      req.params.get('bookingStatus') === 'Confirmed' &&
      req.params.get('overlayType') === 'Holiday' &&
      req.params.get('demandLevel') === 'High' &&
      req.params.get('searchText') === 'BK-1001' &&
      req.params.get('pageNumber') === '2' &&
      req.params.get('sortDirection') === 'desc'
    );
    expect(report.request.method).toBe('GET');
    report.flush(reportResponse());
  });

  it('posts export requests with normalized filters', () => {
    service.export('booking-report', {
      hotelId: 'hotel-1',
      exportFormat: 'Excel',
      filters: {
        hotelId: 'hotel-1',
        searchText: ' BK-1001 ',
        bookingStatus: ' Confirmed ',
        overlayType: ' Holiday ',
        demandLevel: ' High ',
      },
    }).subscribe();

    const request = http.expectOne('/api/v1/reports/booking-report/export');
    expect(request.request.method).toBe('POST');
    expect(request.request.body.exportFormat).toBe('Excel');
    expect(request.request.body.filters.searchText).toBe('BK-1001');
    expect(request.request.body.filters.bookingStatus).toBe('Confirmed');
    expect(request.request.body.filters.overlayType).toBe('Holiday');
    expect(request.request.body.filters.demandLevel).toBe('High');
    request.flush({ exportId: 'export-1', reportCode: 'booking-report', exportFormat: 'Excel', exportStatus: 'Completed', requestedOnUtc: '2026-05-15T00:00:00Z' });
  });

  function expectGet(url: string, param: string, value: string) {
    const request = http.expectOne(req => req.url === url && req.params.get(param) === value);
    expect(request.request.method).toBe('GET');
    request.flush({});
  }
});

function reportResponse() {
  return {
    reportCode: 'booking-report',
    reportName: 'Booking Report',
    reportCategory: 'Reservation',
    summary: { totalRecords: 1, totalAmount: 1000, totalPaid: 500, totalBalance: 500 },
    columns: [{ key: 'bookingNumber', label: 'Booking Number', dataType: 'text', align: 'left' }],
    rows: [{ bookingNumber: 'BK-1001' }],
    totalCount: 1,
    pageNumber: 2,
    pageSize: 50,
    sortBy: 'guestName',
    sortDirection: 'desc',
  };
}
