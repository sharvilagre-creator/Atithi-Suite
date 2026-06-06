import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FinanceReportsService } from './finance-reports.service';

describe('FinanceReportsService', () => {
  let service: FinanceReportsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(FinanceReportsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads finance reports with query filters', () => {
    service.trialBalance({ hotelId: 'hotel-1', fromDate: '2026-06-01', toDate: '2026-06-30' }).subscribe(rows => expect(rows).toEqual([]));
    const trial = http.expectOne(req => req.url === '/api/v1/finance/reports/trial-balance');
    expect(trial.request.params.get('hotelId')).toBe('hotel-1');
    trial.flush([]);

    service.dayBook({ hotelId: 'hotel-1', fromDate: '2026-06-01', toDate: '2026-06-30' }).subscribe(rows => expect(rows).toEqual([]));
    const dayBook = http.expectOne(req => req.url === '/api/v1/finance/reports/day-book');
    expect(dayBook.request.method).toBe('GET');
    dayBook.flush([]);
  });

  it('loads sub-ledgers and cashier actions', () => {
    service.receivableAgeing({ hotelId: 'hotel-1', asOfDate: '2026-06-03' }).subscribe(rows => expect(rows).toEqual([]));
    http.expectOne('/api/v1/finance/receivables/ageing?hotelId=hotel-1&asOfDate=2026-06-03').flush([]);

    service.openCashierShift({ hotelId: 'hotel-1', openingCashAmount: 100 }).subscribe(row => expect(row.shiftStatus).toBe('Open'));
    const open = http.expectOne('/api/v1/finance/cashier-shifts');
    expect(open.request.method).toBe('POST');
    open.flush({ cashierShiftSessionId: 'shift-1', hotelId: 'hotel-1', userId: 'user-1', shiftNumber: 'SHIFT-1', openingCashAmount: 100, expectedCashAmount: 100, shiftStatus: 'Open' });
  });
});
