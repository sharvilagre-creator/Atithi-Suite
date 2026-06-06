import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';
import { OtaSettlementDetailPageComponent } from './ota-settlement-detail-page.component';

describe('OtaSettlementDetailPageComponent', () => {
  it('renders batch summary and runs batch actions', async () => {
    const settlements = service();
    const fixture = await create({ batchId: 'batch-1' }, settlements);
    fixture.detectChanges();

    expect(settlements.batch).toHaveBeenCalledWith('batch-1');
    expect(fixture.nativeElement.textContent).toContain('SETTLE-1');
    expect(fixture.nativeElement.textContent).toContain('Settlement Lines');
    expect(fixture.nativeElement.textContent).toContain('Imports');

    fixture.componentInstance.validateBatch();
    fixture.componentInstance.autoMatchBatch();
    fixture.componentInstance.markReadyBatch();

    expect(settlements.validateBatch).toHaveBeenCalledWith('batch-1');
    expect(settlements.autoMatch).toHaveBeenCalledWith('batch-1', expect.any(Object));
    expect(settlements.markReady).toHaveBeenCalledWith('batch-1', expect.any(Object));
  });

  it('renders line detail, deductions, accept difference, match, and dispute actions', async () => {
    const settlements = service();
    const fixture = await create({ lineId: 'line-1' }, settlements);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    component.reason = 'reviewed';
    component.bookingId = 'booking-1';

    component.match();
    component.acceptDifference();
    component.createDispute();

    expect(fixture.nativeElement.textContent).toContain('OTA commission');
    expect(settlements.matchLine).toHaveBeenCalledWith('line-1', expect.objectContaining({ bookingId: 'booking-1', reason: 'reviewed' }));
    expect(settlements.acceptDifference).toHaveBeenCalledWith('line-1', expect.objectContaining({ reason: 'reviewed' }));
    expect(settlements.createDispute).toHaveBeenCalledWith(expect.objectContaining({ lineId: 'line-1', reason: 'reviewed' }));
  });

  it('validates required reason for line actions and shows load errors', async () => {
    const settlements = service();
    const fixture = await create({ lineId: 'line-1' }, settlements);
    fixture.detectChanges();

    fixture.componentInstance.reason = '';
    fixture.componentInstance.acceptDifference();

    expect(fixture.componentInstance.error).toBe('Reason is required.');

    settlements.line.mockReturnValueOnce(throwError(() => ({ error: { message: 'Line failed' } })));
    fixture.componentInstance.load();
    expect(fixture.componentInstance.error).toBe('Line failed');
  });

  async function create(params: Record<string, string>, settlements: any) {
    TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [OtaSettlementDetailPageComponent],
      providers: [
        provideRouter([]),
        { provide: OtaSettlementFinanceService, useValue: settlements },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap(params) } } },
      ],
    }).compileComponents();
    return TestBed.createComponent(OtaSettlementDetailPageComponent);
  }

  function service() {
    return {
      batch: vi.fn().mockReturnValue(of(batch())),
      line: vi.fn().mockReturnValue(of(line())),
      validateBatch: vi.fn().mockReturnValue(of({ success: true, message: 'Validated' })),
      autoMatch: vi.fn().mockReturnValue(of({ success: true, message: 'Matched' })),
      markReady: vi.fn().mockReturnValue(of({ success: true, message: 'Ready' })),
      matchLine: vi.fn().mockReturnValue(of({ success: true, message: 'Line matched' })),
      acceptDifference: vi.fn().mockReturnValue(of({ success: true, message: 'Accepted' })),
      createDispute: vi.fn().mockReturnValue(of({ success: true, message: 'Disputed' })),
    };
  }

  function batch() {
    return {
      batchId: 'batch-1',
      batchNumber: 'SETTLE-1',
      grossAmount: 1000,
      netAmount: 900,
      bankMatchedAmount: 0,
      differenceAmount: 0,
      matchedLineCount: 1,
      lineCount: 1,
      batchStatus: 'Imported',
      postingStatus: 'NotReady',
      channelName: 'Booking.com',
      lines: [line()],
      importFiles: [{ fileName: 'settlement.csv', importStatus: 'Imported', parsedLineCount: 1, failedLineCount: 0 }],
      bankMatches: [],
      accountingPostings: [],
      statusHistory: [{ entityType: 'Batch', action: 'Import', fromStatus: 'Draft', toStatus: 'Imported' }],
    } as any;
  }

  function line() {
    return {
      lineId: 'line-1',
      externalReservationId: 'EXT-1',
      bookingId: 'booking-1',
      netAmount: 900,
      pmsExpectedAmount: 875,
      differenceAmount: 25,
      matchStatus: 'Mismatched',
      suggestedAction: 'ReviewDifference',
      rowVersion: 'rv',
      deductions: [{ deductionType: 'Commission', deductionLabel: 'OTA commission', amount: 80, accountMappingKey: 'OTA_COMMISSION' }],
      disputes: [],
      statusHistory: [],
    } as any;
  }
});
