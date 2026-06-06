import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';
import { OtaSettlementDisputesPageComponent } from './ota-settlement-disputes-page.component';

describe('OtaSettlementDisputesPageComponent', () => {
  let settlements: any;

  beforeEach(async () => {
    settlements = {
      disputes: vi.fn().mockReturnValue(of({ items: [dispute()], totalCount: 1, page: 1, pageSize: 25 })),
      updateDispute: vi.fn().mockReturnValue(of({ success: true, message: 'Updated' })),
    };
    await TestBed.configureTestingModule({
      imports: [OtaSettlementDisputesPageComponent],
      providers: [{ provide: OtaSettlementFinanceService, useValue: settlements }],
    }).compileComponents();
  });

  it('loads disputes with filters and renders actions', () => {
    const fixture = TestBed.createComponent(OtaSettlementDisputesPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.status = 'Open';
    fixture.componentInstance.search = 'ticket';
    fixture.componentInstance.load();
    fixture.detectChanges();

    expect(settlements.disputes).toHaveBeenLastCalledWith(expect.objectContaining({ disputeStatus: 'Open', search: 'ticket' }));
    expect(fixture.nativeElement.textContent).toContain('AmountMismatch');
    expect(fixture.nativeElement.querySelectorAll('button').length).toBeGreaterThanOrEqual(4);
  });

  it('updates dispute status and reloads', () => {
    const fixture = TestBed.createComponent(OtaSettlementDisputesPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.update(dispute(), 'Resolved');

    expect(settlements.updateDispute).toHaveBeenCalledWith('dispute-1', expect.objectContaining({ disputeStatus: 'Resolved' }));
    expect(fixture.componentInstance.message).toBe('Updated');
  });

  it('shows load and update errors', () => {
    settlements.disputes.mockReturnValueOnce(throwError(() => ({ error: { message: 'Load failed' } })));
    const fixture = TestBed.createComponent(OtaSettlementDisputesPageComponent);
    fixture.detectChanges();
    expect(fixture.componentInstance.error).toBe('Load failed');

    settlements.updateDispute.mockReturnValueOnce(throwError(() => ({ error: { message: 'Update failed' } })));
    fixture.componentInstance.update(dispute(), 'Rejected');
    expect(fixture.componentInstance.error).toBe('Update failed');
  });

  function dispute() {
    return {
      disputeId: 'dispute-1',
      lineId: 'line-1',
      batchId: 'batch-1',
      disputeType: 'AmountMismatch',
      disputeAmount: 25,
      disputeStatus: 'Open',
      otaTicketReference: 'T-1',
      reason: 'Mismatch',
      rowVersion: 'rv',
    } as any;
  }
});
