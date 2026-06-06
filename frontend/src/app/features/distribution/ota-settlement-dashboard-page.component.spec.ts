import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';
import { OtaSettlementDashboardPageComponent } from './ota-settlement-dashboard-page.component';

describe('OtaSettlementDashboardPageComponent', () => {
  let settlements: any;

  beforeEach(async () => {
    settlements = { dashboard: vi.fn().mockReturnValue(of(dashboard())) };
    await TestBed.configureTestingModule({
      imports: [OtaSettlementDashboardPageComponent],
      providers: [provideRouter([]), { provide: OtaSettlementFinanceService, useValue: settlements }],
    }).compileComponents();
  });

  it('renders KPI cards, OTA-wise summaries, links, and applies date filters', () => {
    const fixture = TestBed.createComponent(OtaSettlementDashboardPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.dateFrom = '2026-06-01';
    fixture.componentInstance.dateTo = '2026-06-07';
    fixture.componentInstance.load();
    fixture.detectChanges();

    expect(settlements.dashboard).toHaveBeenLastCalledWith({ dateFrom: '2026-06-01', dateTo: '2026-06-07' });
    expect(fixture.nativeElement.textContent).toContain('Expected');
    expect(fixture.nativeElement.textContent).toContain('Booking.com');
    expect(fixture.nativeElement.querySelectorAll('a').length).toBeGreaterThanOrEqual(4);
  });

  it('renders empty state and error state', () => {
    settlements.dashboard.mockReturnValueOnce(of({ ...dashboard(), channelSummaries: [] }));
    const emptyFixture = TestBed.createComponent(OtaSettlementDashboardPageComponent);
    emptyFixture.detectChanges();
    expect(emptyFixture.nativeElement.textContent).toContain('No settlement dashboard data found.');

    settlements.dashboard.mockReturnValueOnce(throwError(() => ({ error: { message: 'Dashboard failed' } })));
    const errorFixture = TestBed.createComponent(OtaSettlementDashboardPageComponent);
    errorFixture.detectChanges();
    expect(errorFixture.componentInstance.error).toBe('Dashboard failed');
  });

  function dashboard() {
    return {
      expectedAmount: 900,
      settledAmount: 500,
      openAmount: 400,
      disputedAmount: 25,
      openBatchCount: 1,
      unmatchedLineCount: 2,
      postingPendingCount: 1,
      channelSummaries: [
        {
          otaChannelId: 1,
          channelCode: 'BOOKING_COM',
          channelName: 'Booking.com',
          expectedAmount: 900,
          settledAmount: 500,
          disputedAmount: 25,
          batchCount: 1,
          unmatchedLineCount: 2,
        },
      ],
    };
  }
});
