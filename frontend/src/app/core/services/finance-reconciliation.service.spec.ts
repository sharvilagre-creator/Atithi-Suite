import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FinanceReconciliationService } from './finance-reconciliation.service';

describe('FinanceReconciliationService', () => {
  let service: FinanceReconciliationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(FinanceReconciliationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('imports, matches, ignores, and loads candidate lines', () => {
    service.importLines({ hotelId: 'hotel-1', bankAccountId: 'bank-1', lines: [{ statementDate: '2026-06-03', creditAmount: 1000, debitAmount: 0 }] }).subscribe(rows => expect(rows.length).toBe(1));
    const importRequest = http.expectOne('/api/v1/finance/bank-reconciliation-lines');
    expect(importRequest.request.method).toBe('POST');
    importRequest.flush([{ bankReconciliationLineId: 'line-1', hotelId: 'hotel-1', bankAccountId: 'bank-1', statementDate: '2026-06-03', debitAmount: 0, creditAmount: 1000, matchStatus: 'Unmatched' }]);

    service.match('line-1', { cashBankLedgerEntryId: 'cash-1', reason: 'Matched' }).subscribe(row => expect(row.matchStatus).toBe('ManuallyMatched'));
    http.expectOne('/api/v1/finance/bank-reconciliation-lines/line-1/match').flush({ bankReconciliationLineId: 'line-1', hotelId: 'hotel-1', bankAccountId: 'bank-1', statementDate: '2026-06-03', debitAmount: 0, creditAmount: 1000, matchedCashBankLedgerEntryId: 'cash-1', matchStatus: 'ManuallyMatched' });

    service.ignore('line-1', { reason: 'Bank fee' }).subscribe(row => expect(row.matchStatus).toBe('Ignored'));
    http.expectOne('/api/v1/finance/bank-reconciliation-lines/line-1/ignore').flush({ bankReconciliationLineId: 'line-1', hotelId: 'hotel-1', bankAccountId: 'bank-1', statementDate: '2026-06-03', debitAmount: 0, creditAmount: 1000, matchStatus: 'Ignored' });

    service.candidates({ hotelId: 'hotel-1', bankAccountId: 'bank-1', amount: 1000, statementDate: '2026-06-03' }).subscribe(rows => expect(rows).toEqual([]));
    const candidates = http.expectOne(req => req.url === '/api/v1/finance/bank-reconciliation-lines/candidates');
    expect(candidates.request.params.get('amount')).toBe('1000');
    candidates.flush([]);
  });
});
