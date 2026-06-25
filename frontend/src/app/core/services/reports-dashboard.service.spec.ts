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

  it('repairs mojibake report metadata and rows', () => {
    service.definitions().subscribe(result => {
      expect(result[0].reportName).toBe('\u092c\u0941\u0915\u093f\u0902\u0917 \u0930\u093f\u092a\u094b\u0930\u094d\u091f');
    });

    const definitions = http.expectOne('/api/v1/reports/definitions');
    expect(definitions.request.method).toBe('GET');
    definitions.flush([
      {
        id: 1,
        reportCode: 'booking-report',
        reportName: '\u00e0\u00a4\u00ac\u00e0\u00a5\u0081\u00e0\u00a4\u0095\u00e0\u00a4\u00bf\u00e0\u00a4\u0082\u00e0\u00a4\u0097\u0020\u00e0\u00a4\u00b0\u00e0\u00a4\u00bf\u00e0\u00a4\u00aa\u00e0\u00a5\u008b\u00e0\u00a4\u00b0\u00e0\u00a5\u008d\u00e0\u00a4\u009f',
        reportCategory: 'Reservation',
        supportsExportExcel: true,
        supportsExportPdf: true,
        displayOrder: 1,
        status: 'Active',
      },
    ]);

    service.report('booking-report').subscribe(result => {
      expect(result.reportName).toBe('\u092c\u0941\u0915\u093f\u0902\u0917 \u0930\u093f\u092a\u094b\u0930\u094d\u091f');
      expect(result.columns[0].label).toBe('\u0916\u094b\u0932\u0940 \u092a\u094d\u0930\u0915\u093e\u0930');
      expect(String(result.rows[0]['roomTypeName'])).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
    });

    const report = http.expectOne('/api/v1/reports/booking-report');
    expect(report.request.method).toBe('GET');
    report.flush({
      reportCode: 'booking-report',
      reportName: '\u00e0\u00a4\u00ac\u00e0\u00a5\u0081\u00e0\u00a4\u0095\u00e0\u00a4\u00bf\u00e0\u00a4\u0082\u00e0\u00a4\u0097\u0020\u00e0\u00a4\u00b0\u00e0\u00a4\u00bf\u00e0\u00a4\u00aa\u00e0\u00a5\u008b\u00e0\u00a4\u00b0\u00e0\u00a5\u008d\u00e0\u00a4\u009f',
      reportCategory: 'Reservation',
      summary: { totalRecords: 1, totalAmount: 9800, totalPaid: 9800, totalBalance: 0 },
      columns: [
        {
          key: 'roomTypeName',
          label: '\u00e0\u00a4\u0096\u00e0\u00a5\u008b\u00e0\u00a4\u00b2\u00e0\u00a5\u0080\u0020\u00e0\u00a4\u00aa\u00e0\u00a5\u008d\u00e0\u00a4\u00b0\u00e0\u00a4\u0095\u00e0\u00a4\u00be\u00e0\u00a4\u00b0',
          dataType: 'text',
          align: 'left',
        },
      ],
      rows: [
        {
          roomTypeName: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae',
        },
      ],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 20,
      sortBy: 'roomTypeName',
      sortDirection: 'asc',
    });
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
