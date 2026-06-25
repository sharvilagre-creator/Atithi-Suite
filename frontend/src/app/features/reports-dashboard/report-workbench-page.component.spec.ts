import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../core/services/reports-dashboard.service';
import { TranslationService } from '../../core/services/translation.service';
import { ShellTopFilterDrawerService } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { ReportWorkbenchPageComponent } from './report-workbench-page.component';

class FakeTranslationService {
  private readonly labels: Record<string, string> = {
    'reports.summary.totalRecords': 'Total Records',
    'reports.summary.totalAmount': 'Total Amount',
    'reports.summary.totalPaid': 'Total Paid',
    'reports.summary.totalBalance': 'Total Balance',
    'reports.filters.overlayType': 'Demand Overlay',
    'reports.filters.demandLevel': 'Demand Level',
    'reports.filters.allDemandDates': 'All demand dates',
    'reports.filters.allDemandLevels': 'All demand levels',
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

describe('ReportWorkbenchPageComponent', () => {
  let fixture: ComponentFixture<ReportWorkbenchPageComponent>;
  let api: ReturnType<typeof reportsDashboardService>;
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    api = reportsDashboardService();
    router = { navigate: vi.fn() };
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: vi.fn(() => 'blob:report-export') });
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: vi.fn() });
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

    await TestBed.configureTestingModule({
      imports: [ReportWorkbenchPageComponent],
      providers: [
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ reportCode: 'booking-report' })) } },
        { provide: RateInventoryService, useValue: rateInventoryService() },
        { provide: ReportsDashboardService, useValue: api },
        { provide: Router, useValue: router },
        ShellTopFilterDrawerService,
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ReportWorkbenchPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('loads definitions, hotels, summary cards, and report rows', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(api.definitions).toHaveBeenCalled();
    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({ hotelId: 'hotel-1', pageNumber: 1, pageSize: 25 }));
    expect(text).toContain('Booking Report');
    expect(text).toContain('Total Records');
    expect(text).toContain('BK-1001');
    expect(text).toContain('\u0928\u093f\u0936\u094d\u091a\u093f\u0924');
    const table = fixture.nativeElement.querySelector('table.report-workbench-grid') as HTMLTableElement;
    expect(table.classList.contains('pms-table')).toBe(true);
    expect(fixture.nativeElement.querySelector('.scroll-columns .worksheet-title')?.textContent).toContain('Booking Report');
    expect(fixture.nativeElement.querySelector('.rw-pager.pms-pager')).not.toBeNull();
  });

  it('repairs mojibake row values at render time', () => {
    fixture.componentInstance.report = {
      ...reportResponse(),
      columns: [
        { key: 'roomTypeName', label: '\u0916\u094b\u0932\u0940 \u092a\u094d\u0930\u0915\u093e\u0930', dataType: 'text', align: 'left' },
        { key: 'bookingSourceName', label: '\u0938\u094d\u0930\u094b\u0924', dataType: 'text', align: 'left' },
      ],
      rows: [
        {
          roomTypeName: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae',
          bookingSourceName: '\u00e0\u00a4\u00ab\u00e0\u00a5\u008d\u00e0\u00a4\u00b0\u00e0\u00a4\u0082\u00e0\u00a4\u009f\u0020\u00e0\u00a4\u00a1\u00e0\u00a5\u0087\u00e0\u00a4\u00b8\u00e0\u00a5\u008d\u00e0\u00a4\u0095',
        },
      ],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 25,
    };
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
    expect(text).toContain('\u092b\u094d\u0930\u0902\u091f \u0921\u0947\u0938\u094d\u0915');
  });

  it('moves booking report filters into the top filter drawer', () => {
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('.rw-toolbar')).toBeNull();
    expect(shellFilters.fields().map(field => field.id)).toEqual([
      'reportCode',
      'hotelId',
      'fromDate',
      'toDate',
      'bookingStatus',
      'paymentStatus',
      'overlayType',
      'demandLevel',
      'searchText',
    ]);
    expect(shellFilters.values()).toEqual(expect.objectContaining({
      reportCode: 'booking-report',
      hotelId: 'hotel-1',
      bookingStatus: '',
      paymentStatus: '',
      overlayType: '',
      demandLevel: '',
      searchText: '',
    }));
  });

  it('sorts, paginates, and changes page size through server-side queries', () => {
    fixture.componentInstance.sort('guestName');
    fixture.detectChanges();
    const sortedHeader = fixture.nativeElement.querySelector('th[aria-sort="ascending"]') as HTMLTableCellElement;
    expect(sortedHeader.textContent).toContain('Guest Name');
    expect(sortedHeader.querySelector('button')?.classList.contains('asc')).toBe(true);

    fixture.componentInstance.next();
    fixture.componentInstance.pageSizeChanged(50);
    fixture.detectChanges();

    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({ sortBy: 'guestName', sortDirection: 'asc' }));
    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({ pageSize: 50, pageNumber: 1 }));
  });

  it('passes demand-calendar filters to report queries and exports', () => {
    api.report.mockClear();
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    shellFilters.setFilter('overlayType', 'Season');
    shellFilters.setFilter('demandLevel', 'Peak');
    shellFilters.applyFilters();
    fixture.componentInstance.export('Excel');
    fixture.detectChanges();

    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({
      overlayType: 'Season',
      demandLevel: 'Peak',
      pageSize: 200,
    }));
    expect(api.export).not.toHaveBeenCalled();
    expect(shellFilters.fields().find(field => field.id === 'overlayType')?.label).toBe('Demand Overlay');
  });

  it('keeps requested pagination when a report response contains a full row set', () => {
    const rows = Array.from({ length: 30 }, (_, index) => ({
      bookingNumber: `BK-${String(index + 1).padStart(4, '0')}`,
      guestName: `Guest ${index + 1}`,
      bookingStatus: 'Confirmed',
      bookingStatusLabel: 'Confirmed',
      grandTotal: index + 1,
    }));

    api.report.mockReturnValueOnce(of({
      ...reportResponse(),
      rows,
      totalCount: 30,
      pageNumber: 1,
      pageSize: 25,
    }));

    fixture.componentInstance.changePage({ pageIndex: 1, pageSize: 25 });
    fixture.detectChanges();

    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({ pageNumber: 2, pageSize: 25 }));
    expect(fixture.componentInstance.pageNumber).toBe(2);
    expect(fixture.componentInstance.rows).toHaveLength(5);
    expect(fixture.componentInstance.rows[0]['bookingNumber']).toBe('BK-0026');
    expect(fixture.nativeElement.textContent).toContain('BK-0026');
    expect(fixture.nativeElement.textContent).not.toContain('BK-0001');
  });

  it('exports a user-friendly Excel workbook and prints the current report', async () => {
    const print = vi.spyOn(window, 'print').mockImplementation(() => undefined);

    api.report.mockClear();
    fixture.componentInstance.export('Excel');
    fixture.componentInstance.print();
    fixture.detectChanges();

    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({
      hotelId: 'hotel-1',
      pageNumber: 1,
      pageSize: 200,
    }));
    expect(api.export).not.toHaveBeenCalled();
    expect(URL.createObjectURL).toHaveBeenCalled();
    expect(HTMLAnchorElement.prototype.click).toHaveBeenCalled();
    expect(print).toHaveBeenCalled();
    const workbookHtml = await lastCreatedBlobText();
    expect(workbookHtml).toContain('class="report-title-table"');
    expect(workbookHtml).toContain('class="meta-table"');
    expect(workbookHtml).toContain('class="summary-table"');
    expect(workbookHtml).toContain('class="report-workbook"');
    expect(workbookHtml).toContain('Report filters');
    expect(workbookHtml).toContain('Summary');
    expect(workbookHtml).toContain('Booking Number');
    expect(workbookHtml).toContain('Generated from Atithi Suite');
    expect(workbookHtml).not.toContain('colspan="12"');
    expect(fixture.nativeElement.textContent).toContain('.xls downloaded to your browser Downloads folder.');
    print.mockRestore();
  });

  it.each([
    'booking-report',
    'arrival-report',
    'departure-report',
    'in-house-guest-report',
    'cancellation-report',
    'no-show-report',
    'daily-occupancy-report',
    'payment-collection-report',
    'balance-due-report',
    'invoice-report',
    'tax-report',
    'housekeeping-task-report',
    'maintenance-request-report',
  ])('downloads Excel for %s through the shared report workbench', reportCode => {
    api.report.mockClear();
    api.report.mockReturnValueOnce(of({
      ...reportResponse(),
      reportCode,
      reportName: reportCode,
      totalCount: 1,
    }));

    fixture.componentInstance.reportCode = reportCode;
    fixture.componentInstance.export('Excel');
    fixture.detectChanges();

    expect(api.report).toHaveBeenCalledWith(reportCode, expect.objectContaining({ pageNumber: 1, pageSize: 200 }));
    expect(api.export).not.toHaveBeenCalled();
    expect(HTMLAnchorElement.prototype.click).toHaveBeenCalled();
  });

  it.each([
    'booking-report',
    'arrival-report',
    'departure-report',
    'in-house-guest-report',
    'cancellation-report',
    'no-show-report',
    'daily-occupancy-report',
    'payment-collection-report',
    'balance-due-report',
    'invoice-report',
    'tax-report',
    'housekeeping-task-report',
    'maintenance-request-report',
  ])('opens a user-friendly PDF print layout for %s', reportCode => {
    const write = vi.fn();
    const popup = {
      document: { write, close: vi.fn() },
      focus: vi.fn(),
      print: vi.fn(),
    } as unknown as Window;
    vi.spyOn(window, 'open').mockReturnValue(popup);
    api.report.mockClear();
    api.report.mockReturnValueOnce(of({
      ...reportResponse(),
      reportCode,
      reportName: reportCode,
      reportCategory: 'Reservation',
      totalCount: 1,
    }));

    fixture.componentInstance.reportCode = reportCode;
    fixture.componentInstance.export('Pdf');
    fixture.detectChanges();

    const html = String(write.mock.calls[0]?.[0] ?? '');
    expect(api.report).toHaveBeenCalledWith(reportCode, expect.objectContaining({ pageNumber: 1, pageSize: 200 }));
    expect(api.export).not.toHaveBeenCalled();
    expect(html).toContain('class="report-shell"');
    expect(html).toContain('class="filter-grid"');
    expect(html).toContain('class="summary-grid"');
    expect(html).toContain('Generated from Atithi Suite');
    expect(popup.print).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('opened for printing');
  });

  it('automatically clears PDF export success messages', () => {
    vi.useFakeTimers();
    const popup = {
      document: { write: vi.fn(), close: vi.fn() },
      focus: vi.fn(),
      print: vi.fn(),
    } as unknown as Window;
    vi.spyOn(window, 'open').mockReturnValue(popup);

    fixture.componentInstance.export('Pdf');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('opened for printing');

    vi.advanceTimersByTime(5000);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('opened for printing');
    vi.useRealTimers();
  });

  it('shows backend errors and reset restores filters', () => {
    api.report.mockReturnValueOnce(throwError(() => ({ error: { message: 'Report unavailable.' } })));

    fixture.componentInstance.searchText = 'BK';
    fixture.componentInstance.viewReport();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Report unavailable.');

    api.report.mockReturnValue(of(reportResponse()));
    fixture.componentInstance.reset();
    fixture.detectChanges();
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.componentInstance.searchText).toBe('');
    expect(fixture.componentInstance.overlayType).toBe('');
    expect(fixture.componentInstance.demandLevel).toBe('');
    expect(fixture.componentInstance.pageSize).toBe(25);
    expect(shellFilters.values()).toEqual(expect.objectContaining({
      searchText: '',
      overlayType: '',
      demandLevel: '',
    }));
  });

  it('navigates when report selection changes', () => {
    fixture.componentInstance.reportChanged('invoice-report');

    expect(router.navigate).toHaveBeenCalledWith(['/admin/reports', 'invoice-report']);
  });
});

function rateInventoryService() {
  return {
    listHotels: vi.fn(() => of([{ id: 'hotel-1', code: 'HTL', name: 'Atithi Grand Pune', status: 'Active' }])),
  };
}

function reportsDashboardService() {
  return {
    definitions: vi.fn(() => of([
      { id: 1, reportCode: 'booking-report', reportName: 'Booking Report', reportCategory: 'Reservation', supportsExportExcel: true, supportsExportPdf: true, displayOrder: 1, status: 'Active' },
      { id: 2, reportCode: 'invoice-report', reportName: 'Invoice Report', reportCategory: 'Invoice', supportsExportExcel: true, supportsExportPdf: true, displayOrder: 2, status: 'Active' },
    ])),
    report: vi.fn(() => of(reportResponse())),
    export: vi.fn(() => of({ exportId: 'export-1', reportCode: 'booking-report', exportFormat: 'Excel', exportStatus: 'Completed', fileName: 'booking-report.xlsx', requestedOnUtc: '2026-05-15T00:00:00Z' })),
  };
}

async function lastCreatedBlobText() {
  const createObjectUrl = URL.createObjectURL as unknown as { mock: { calls: Array<[Blob]> } };
  const blob = createObjectUrl.mock.calls.at(-1)?.[0];
  return await blob?.text() ?? '';
}

function reportResponse() {
  return {
    reportCode: 'booking-report',
    reportName: 'Booking Report',
    reportCategory: 'Reservation',
    summary: { totalRecords: 2, totalAmount: 1000, totalPaid: 750, totalBalance: 250 },
    columns: [
      { key: 'bookingNumber', label: 'Booking Number', dataType: 'text', align: 'left' },
      { key: 'guestName', label: 'Guest Name', dataType: 'text', align: 'left' },
      { key: 'bookingStatus', label: 'Booking Status', dataType: 'text', align: 'left' },
      { key: 'grandTotal', label: 'Grand Total', dataType: 'currency', align: 'right' },
    ],
    rows: [
      { bookingNumber: 'BK-1001', guestName: 'Asha Patel', bookingStatus: 'Confirmed', bookingStatusLabel: '\u0928\u093f\u0936\u094d\u091a\u093f\u0924', grandTotal: 1000 },
      { bookingNumber: 'BK-1002', guestName: 'Ravi Shah', bookingStatus: 'CheckedIn', bookingStatusLabel: 'Checked in', grandTotal: 1500 },
    ],
    totalCount: 50,
    pageNumber: 1,
    pageSize: 25,
    sortBy: '',
    sortDirection: 'asc',
  };
}
