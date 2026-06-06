import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';
import { OtaSettlementWorkbenchPageComponent } from './ota-settlement-workbench-page.component';

describe('OtaSettlementWorkbenchPageComponent', () => {
  let settlements: any;

  beforeEach(async () => {
    settlements = {
      lines: vi.fn().mockReturnValue(of({ items: [line()], totalCount: 1, page: 1, pageSize: 25 })),
      autoMatch: vi.fn().mockReturnValue(of({ success: true, message: 'Auto matched' })),
      unmatchLine: vi.fn().mockReturnValue(of({ success: true, message: 'Unmatched' })),
    };
    await TestBed.configureTestingModule({
      imports: [OtaSettlementWorkbenchPageComponent],
      providers: [provideRouter([]), { provide: OtaSettlementFinanceService, useValue: settlements }],
    }).compileComponents();
  });

  it('loads lines with filters and renders action controls', () => {
    const fixture = TestBed.createComponent(OtaSettlementWorkbenchPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.batchId = 'batch-1';
    fixture.componentInstance.matchStatus = 'Unmatched';
    fixture.componentInstance.load();
    fixture.detectChanges();

    expect(settlements.lines).toHaveBeenLastCalledWith(expect.objectContaining({ batchId: 'batch-1', matchStatus: 'Unmatched' }));
    expect(fixture.nativeElement.textContent).toContain('EXT-1');
    expect(fixture.nativeElement.querySelectorAll('button').length).toBeGreaterThanOrEqual(3);
  });

  it('runs auto-match and unmatch then reloads', () => {
    const fixture = TestBed.createComponent(OtaSettlementWorkbenchPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.batchId = 'batch-1';

    fixture.componentInstance.autoMatch();
    fixture.componentInstance.unmatch(line());

    expect(settlements.autoMatch).toHaveBeenCalledWith('batch-1', expect.objectContaining({ reason: expect.any(String) }));
    expect(settlements.unmatchLine).toHaveBeenCalledWith('line-1', expect.objectContaining({ reason: expect.any(String) }));
    expect(fixture.componentInstance.message).toBe('Unmatched');
  });

  it('shows loading errors', () => {
    settlements.lines.mockReturnValueOnce(throwError(() => ({ error: { message: 'Lines failed' } })));
    const fixture = TestBed.createComponent(OtaSettlementWorkbenchPageComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.error).toBe('Lines failed');
  });

  function line() {
    return {
      lineId: 'line-1',
      batchId: 'batch-1',
      externalReservationId: 'EXT-1',
      guestName: 'P***h',
      paymentCollectType: 'HotelCollect',
      netAmount: 900,
      pmsExpectedAmount: 900,
      differenceAmount: 0,
      matchStatus: 'Matched',
      rowVersion: 'rv',
    } as any;
  }
});
