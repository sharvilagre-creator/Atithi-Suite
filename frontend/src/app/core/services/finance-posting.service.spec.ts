import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FinancePostingService } from './finance-posting.service';

describe('FinancePostingService', () => {
  let service: FinancePostingService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(FinancePostingService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('queues source documents and retries failed queue items', () => {
    service.queueSource({ hotelId: 'hotel-1', sourceId: 'source-1', sourceType: 'Invoice', eventCode: 'INVOICE_POSTED', postingDate: '2026-06-03', amount: 1000, taxableAmount: 900, taxAmount: 100, cashBankAmount: 1000 }).subscribe(row => expect(row.queueStatus).toBe('Pending'));
    const source = http.expectOne('/api/v1/finance/postings/source');
    expect(source.request.method).toBe('POST');
    source.flush({ accountingPostingQueueId: 'queue-1', hotelId: 'hotel-1', eventCode: 'INVOICE_POSTED', sourceType: 'Invoice', sourceId: 'source-1', postingDate: '2026-06-03', queueStatus: 'Pending', attemptCount: 0, createdOnUtc: '2026-06-03T00:00:00Z' });

    service.retry('queue-1').subscribe(row => expect(row.queueStatus).toBe('Posted'));
    const retry = http.expectOne('/api/v1/finance/postings/retry/queue-1');
    expect(retry.request.method).toBe('POST');
    retry.flush({ accountingPostingQueueId: 'queue-1', hotelId: 'hotel-1', eventCode: 'INVOICE_POSTED', sourceType: 'Invoice', sourceId: 'source-1', postingDate: '2026-06-03', queueStatus: 'Posted', attemptCount: 1, createdOnUtc: '2026-06-03T00:00:00Z' });
  });

  it('passes hotel query parameters for invoice posting and loads journals', () => {
    service.queueInvoice('invoice-1', 'hotel-1', '2026-06-03').subscribe();
    const invoice = http.expectOne(req => req.url === '/api/v1/finance/postings/invoice/invoice-1');
    expect(invoice.request.params.get('hotelId')).toBe('hotel-1');
    expect(invoice.request.params.get('postingDate')).toBe('2026-06-03');
    invoice.flush({ accountingPostingQueueId: 'queue-1', hotelId: 'hotel-1', eventCode: 'INVOICE_POSTED', sourceType: 'Invoice', sourceId: 'invoice-1', postingDate: '2026-06-03', queueStatus: 'Pending', attemptCount: 0, createdOnUtc: '2026-06-03T00:00:00Z' });

    service.journals({ hotelId: 'hotel-1', journalType: 'Manual' }).subscribe(result => expect(result.items).toEqual([]));
    const journals = http.expectOne(req => req.url === '/api/v1/finance/journals');
    expect(journals.request.params.get('journalType')).toBe('Manual');
    journals.flush({ items: [], totalCount: 0, page: 1, pageSize: 25 });
  });
});
