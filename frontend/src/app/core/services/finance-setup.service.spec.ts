import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FinanceSetupService } from './finance-setup.service';

describe('FinanceSetupService', () => {
  let service: FinanceSetupService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(FinanceSetupService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('serializes chart-of-account filters and saves accounting periods', () => {
    service.chartOfAccounts({ hotelId: 'hotel-1', accountType: 'Asset', status: 'Active' }).subscribe(rows => expect(rows).toEqual([]));
    const list = http.expectOne(req => req.url === '/api/v1/finance/chart-of-accounts');
    expect(list.request.params.get('hotelId')).toBe('hotel-1');
    expect(list.request.params.get('accountType')).toBe('Asset');
    list.flush([]);

    service.saveAccountingPeriod({
      hotelId: 'hotel-1',
      fiscalYearId: 'fy-1',
      periodCode: 'JUN26',
      periodName: 'June 2026',
      startDate: '2026-06-01',
      endDate: '2026-06-30',
      periodStatus: 'Open',
    }).subscribe(period => expect(period.periodCode).toBe('JUN26'));
    const save = http.expectOne('/api/v1/finance/accounting-periods');
    expect(save.request.method).toBe('POST');
    save.flush({ accountingPeriodId: 'period-1', fiscalYearId: 'fy-1', hotelId: 'hotel-1', periodCode: 'JUN26', periodName: 'June 2026', startDate: '2026-06-01', endDate: '2026-06-30', periodStatus: 'Open' });
  });

  it('posts posting-rule test payloads and bank account setup', () => {
    service.testPostingRule('rule-1', { postingDate: '2026-06-03', amounts: { Amount: 1000 } }).subscribe(response => expect(response.balanced).toBe(true));
    const test = http.expectOne('/api/v1/finance/posting-rules/rule-1/test');
    expect(test.request.body.amounts.Amount).toBe(1000);
    test.flush({ isValid: true, balanced: true, totalDebit: 1000, totalCredit: 1000, errors: [], lines: [] });

    service.saveBankAccount({ hotelId: 'hotel-1', accountId: 'account-1', bankName: 'Bank', accountDisplayName: 'Main', status: 'Active' }).subscribe(row => expect(row.bankName).toBe('Bank'));
    const bank = http.expectOne('/api/v1/finance/bank-accounts');
    expect(bank.request.method).toBe('POST');
    bank.flush({ bankAccountId: 'bank-1', hotelId: 'hotel-1', accountId: 'account-1', bankName: 'Bank', accountDisplayName: 'Main', status: 'Active' });
  });

  it('serializes ledger mapping filters and saves mapping setup', () => {
    service.ledgerMappings({ hotelId: 'hotel-1', mappingType: 'Revenue', status: 'Active' }).subscribe(rows => expect(rows).toEqual([]));
    const list = http.expectOne(req => req.url === '/api/v1/finance/ledger-mappings');
    expect(list.request.params.get('hotelId')).toBe('hotel-1');
    expect(list.request.params.get('mappingType')).toBe('Revenue');
    list.flush([]);

    service.saveLedgerMapping({
      hotelId: 'hotel-1',
      mappingType: 'Revenue',
      sourceKey: 'ROOM',
      sourceName: 'Room Revenue',
      accountId: 'account-1',
      effectiveFrom: '2026-04-01',
      effectiveTo: null,
      status: 'Active',
    }).subscribe(mapping => expect(mapping.sourceKey).toBe('ROOM'));
    const save = http.expectOne('/api/v1/finance/ledger-mappings');
    expect(save.request.method).toBe('POST');
    save.flush({ ledgerMappingId: 'mapping-1', hotelId: 'hotel-1', mappingType: 'Revenue', sourceKey: 'ROOM', sourceName: 'Room Revenue', accountId: 'account-1', accountCode: '4100', accountName: 'Room Revenue', effectiveFrom: '2026-04-01', effectiveTo: null, status: 'Active' });
  });
});
