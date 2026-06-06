import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OtaSettlementFinanceService } from './ota-settlement-finance.service';

describe('OtaSettlementFinanceService', () => {
  let service: OtaSettlementFinanceService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(OtaSettlementFinanceService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses batch and import endpoints with normalized payloads', () => {
    service.batches({ hotelId: 'hotel-1', status: 'Imported', pageSize: 50 }).subscribe();
    const list = http.expectOne(request => request.url === '/api/v1/admin/ota/settlements/batches');
    expect(list.request.method).toBe('GET');
    expect(list.request.params.get('hotelId')).toBe('hotel-1');
    expect(list.request.params.get('status')).toBe('Imported');
    list.flush({ items: [], totalCount: 0, page: 1, pageSize: 50 });

    service.createBatch(batchRequest({ externalSettlementId: null })).subscribe();
    const create = http.expectOne('/api/v1/admin/ota/settlements/batches');
    expect(create.request.method).toBe('POST');
    expect(create.request.body.externalSettlementId).toBeUndefined();
    create.flush({ success: true, message: 'ok' });

    service.importFile({ ...batchRequest({}), file: new File(['csv'], 'settlement.csv', { type: 'text/csv' }), hasHeaderRow: true }).subscribe();
    const upload = http.expectOne('/api/v1/admin/ota/settlements/import-file');
    expect(upload.request.method).toBe('POST');
    expect(upload.request.body instanceof FormData).toBe(true);
    expect(upload.request.body.get('file')).toBeTruthy();
    expect(upload.request.body.get('batchNumber')).toBe('SETTLE-1');
    upload.flush({ success: true, message: 'ok' });
  });

  it('uses line search and match action endpoints', () => {
    service.lines({ batchId: 'batch-1', matchStatus: 'Unmatched' }).subscribe();
    const lines = http.expectOne(request => request.url === '/api/v1/admin/ota/settlements/lines');
    expect(lines.request.params.get('batchId')).toBe('batch-1');
    expect(lines.request.params.get('matchStatus')).toBe('Unmatched');
    lines.flush({ items: [], totalCount: 0, page: 1, pageSize: 25 });

    service.line('line-1', true).subscribe();
    const line = http.expectOne(request => request.url === '/api/v1/admin/ota/settlements/lines/line-1');
    expect(line.request.params.get('includeRawPayload')).toBe('true');
    line.flush({});

    service.matchLine('line-1', { bookingId: 'booking-1', pmsExpectedAmount: 900, reason: 'manual' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/lines/line-1/match').request.method).toBe('POST');

    service.unmatchLine('line-1', { reason: 'undo' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/lines/line-1/unmatch').request.method).toBe('POST');

    service.acceptDifference('line-1', { acceptedDifferenceAmount: 25, reason: 'rounding' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/lines/line-1/accept-difference').request.method).toBe('POST');

    http.match(() => true).forEach(request => request.flush({ success: true, message: 'ok' }));
  });

  it('uses dashboard, dispute, bank, posting, close, and report endpoints', () => {
    service.dashboard({ dateFrom: '2026-06-01' }).subscribe();
    expect(http.expectOne(request => request.url === '/api/v1/admin/ota/settlements/dashboard').request.method).toBe('GET');

    service.createDispute({ lineId: 'line-1', disputeType: 'AmountMismatch', disputeAmount: 25, reason: 'review' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/disputes').request.method).toBe('POST');

    service.updateDispute('dispute-1', { disputeStatus: 'Resolved', resolutionNote: 'done' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/disputes/dispute-1').request.method).toBe('PUT');

    service.bankMatch('batch-1', { cashBankLedgerEntryId: 'ledger-1', bankDate: '2026-06-08', bankAmount: 900, bankReferenceNumber: 'UTR-1' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/batches/batch-1/bank-match').request.method).toBe('POST');

    service.manualBankMatch('batch-1', { cashBankLedgerEntryId: 'ledger-1', bankDate: '2026-06-08', bankAmount: 875, bankReferenceNumber: 'UTR-2', differenceAmount: 25, reason: 'fee' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/batches/batch-1/manual-bank-match').request.method).toBe('POST');

    service.postAccounting('batch-1', { postingDate: '2026-06-09', processNow: true }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/batches/batch-1/post-accounting').request.method).toBe('POST');

    service.closeBatch('batch-1', { reason: 'done' }).subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/batches/batch-1/close').request.method).toBe('POST');

    service.summaryReport().subscribe();
    expect(http.expectOne('/api/v1/admin/ota/settlements/reports/summary').request.method).toBe('GET');

    service.unmatchedReport({ unmatchedOnly: true }).subscribe();
    expect(http.expectOne(request => request.url === '/api/v1/admin/ota/settlements/reports/unmatched').request.method).toBe('GET');

    http.match(() => true).forEach(request => request.flush({ success: true, message: 'ok' }));
  });

  function batchRequest(overrides: Partial<Parameters<OtaSettlementFinanceService['createBatch']>[0]>) {
    return {
      hotelId: 'hotel-1',
      otaConnectionId: 'connection-1',
      batchNumber: 'SETTLE-1',
      settlementPeriodFrom: '2026-06-01',
      settlementPeriodTo: '2026-06-07',
      currencyCode: 'INR',
      grossAmount: 1000,
      commissionAmount: 80,
      taxAmount: 20,
      tdsAmount: 0,
      netAmount: 900,
      ...overrides,
    };
  }
});
