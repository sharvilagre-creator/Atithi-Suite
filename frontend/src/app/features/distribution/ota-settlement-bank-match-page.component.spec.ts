import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';
import { OtaSettlementBankMatchPageComponent } from './ota-settlement-bank-match-page.component';

describe('OtaSettlementBankMatchPageComponent', () => {
  let settlements: any;

  beforeEach(async () => {
    settlements = {
      batches: vi.fn().mockReturnValue(of({ items: [batch()], totalCount: 1, page: 1, pageSize: 25 })),
      bankMatch: vi.fn().mockReturnValue(of({ success: true, message: 'Bank matched' })),
      manualBankMatch: vi.fn().mockReturnValue(of({ success: true, message: 'Manual matched' })),
      markReady: vi.fn().mockReturnValue(of({ success: true, message: 'Ready' })),
      postAccounting: vi.fn().mockReturnValue(of({ success: true, message: 'Posted' })),
      closeBatch: vi.fn().mockReturnValue(of({ success: true, message: 'Closed' })),
    };
    await TestBed.configureTestingModule({
      imports: [OtaSettlementBankMatchPageComponent],
      providers: [{ provide: OtaSettlementFinanceService, useValue: settlements }],
    }).compileComponents();
  });

  it('loads batches and selects suggested match values', () => {
    const fixture = TestBed.createComponent(OtaSettlementBankMatchPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.select(batch());

    expect(settlements.batches).toHaveBeenCalledWith(expect.objectContaining({ pageSize: 100 }));
    expect(fixture.componentInstance.batchId).toBe('batch-1');
    expect(fixture.componentInstance.bankAmount).toBe(900);
    expect(fixture.nativeElement.textContent).toContain('SETTLE-1');
  });

  it('runs bank, manual bank, posting, close, and reloads', () => {
    const fixture = TestBed.createComponent(OtaSettlementBankMatchPageComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    component.select(batch());
    component.cashBankLedgerEntryId = 'ledger-1';
    component.bankDate = '2026-06-08';
    component.bankReferenceNumber = 'UTR-1';

    component.bankMatch(false);
    component.bankAmount = 875;
    component.bankMatch(true);
    component.markReady();
    component.postAccounting();
    component.close();

    expect(settlements.bankMatch).toHaveBeenCalledWith('batch-1', expect.objectContaining({ cashBankLedgerEntryId: 'ledger-1', differenceAmount: 0 }));
    expect(settlements.manualBankMatch).toHaveBeenCalledWith('batch-1', expect.objectContaining({ differenceAmount: 25 }));
    expect(settlements.markReady).toHaveBeenCalledWith('batch-1', expect.any(Object));
    expect(settlements.postAccounting).toHaveBeenCalledWith('batch-1', expect.any(Object));
    expect(settlements.closeBatch).toHaveBeenCalledWith('batch-1', expect.any(Object));
  });

  it('shows loading and action errors', () => {
    settlements.batches.mockReturnValueOnce(throwError(() => ({ error: { message: 'Batch load failed' } })));
    const fixture = TestBed.createComponent(OtaSettlementBankMatchPageComponent);
    fixture.detectChanges();
    expect(fixture.componentInstance.error).toBe('Batch load failed');

    settlements.bankMatch.mockReturnValueOnce(throwError(() => ({ error: { message: 'Bank failed' } })));
    fixture.componentInstance.select(batch());
    fixture.componentInstance.cashBankLedgerEntryId = 'ledger-1';
    fixture.componentInstance.bankReferenceNumber = 'UTR-1';
    fixture.componentInstance.bankMatch(false);
    expect(fixture.componentInstance.error).toBe('Bank failed');
  });

  function batch() {
    return {
      batchId: 'batch-1',
      batchNumber: 'SETTLE-1',
      channelName: 'Booking.com',
      netAmount: 900,
      bankMatchedAmount: 0,
      differenceAmount: 0,
      matchedLineCount: 1,
      lineCount: 1,
      batchStatus: 'Matched',
      postingStatus: 'NotReady',
      settlementDate: '2026-06-08',
      settlementPeriodTo: '2026-06-07',
    } as any;
  }
});
