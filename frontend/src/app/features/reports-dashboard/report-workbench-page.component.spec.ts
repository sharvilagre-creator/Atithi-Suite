import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../core/services/reports-dashboard.service';
import { TranslationService } from '../../core/services/translation.service';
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

    await TestBed.configureTestingModule({
      imports: [ReportWorkbenchPageComponent],
      providers: [
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ reportCode: 'booking-report' })) } },
        { provide: RateInventoryService, useValue: rateInventoryService() },
        { provide: ReportsDashboardService, useValue: api },
        { provide: Router, useValue: router },
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ReportWorkbenchPageComponent);
    fixture.detectChanges();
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
    expect(table.classList.contains('app-list-table')).toBe(true);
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
    fixture.componentInstance.overlayType = 'Season';
    fixture.componentInstance.demandLevel = 'Peak';
    fixture.componentInstance.viewReport();
    fixture.componentInstance.export('Excel');
    fixture.detectChanges();

    expect(api.report).toHaveBeenCalledWith('booking-report', expect.objectContaining({
      overlayType: 'Season',
      demandLevel: 'Peak',
    }));
    expect(api.export).toHaveBeenCalledWith('booking-report', expect.objectContaining({
      filters: expect.objectContaining({ overlayType: 'Season', demandLevel: 'Peak' }),
    }));
    expect(fixture.nativeElement.textContent).toContain('Demand Overlay');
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

  it('exports and prints the current report', () => {
    const print = vi.spyOn(window, 'print').mockImplementation(() => undefined);

    fixture.componentInstance.export('Excel');
    fixture.componentInstance.print();
    fixture.detectChanges();

    expect(api.export).toHaveBeenCalledWith('booking-report', expect.objectContaining({
      hotelId: 'hotel-1',
      exportFormat: 'Excel',
      filters: expect.objectContaining({ pageNumber: 1, pageSize: 25 }),
    }));
    expect(print).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('booking-report.xlsx queued as Excel.');
    print.mockRestore();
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

    expect(fixture.componentInstance.searchText).toBe('');
    expect(fixture.componentInstance.overlayType).toBe('');
    expect(fixture.componentInstance.demandLevel).toBe('');
    expect(fixture.componentInstance.pageSize).toBe(25);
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
