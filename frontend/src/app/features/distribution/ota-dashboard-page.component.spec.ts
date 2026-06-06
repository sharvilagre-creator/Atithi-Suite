import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaDashboardPageComponent } from './ota-dashboard-page.component';

describe('OtaDashboardPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      dashboard: vi.fn(() => of({ activeConnections: 3, pendingSyncCount: 1 } as any)),
      agodaHealth: vi.fn(() => of({ items: [], totalCount: 0 } as any)),
      expediaHealth: vi.fn(() => of({ items: [], totalCount: 0 } as any)),
      goMmtHealth: vi.fn(() =>
        of({
          items: [
            {
              connectionId: 'go-mmt-1',
              connectionStatus: 'Active',
              makeMyTripEnabled: true,
              goibiboEnabled: true,
              ariPending: 2,
              ariFailed: 1,
              bookingsToday: 4,
              paymentPendingAmount: 1500,
              gstInvoicePending: 3,
              needsReview: 2,
            },
          ],
          totalCount: 1,
        } as any)
      ),
    };

    await TestBed.configureTestingModule({
      imports: [OtaDashboardPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: ota }, provideRouter([])],
    }).compileComponents();
  });

  it('loads Go-MMT health totals on the distribution dashboard', () => {
    const fixture = TestBed.createComponent(OtaDashboardPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const root: HTMLElement = fixture.nativeElement;

    expect(ota.goMmtHealth).toHaveBeenCalledWith({ page: 1, pageSize: 5 });
    expect(component.goMmtTotals.ariFailed).toBe(1);
    expect(component.goMmtTotals.bookingsToday).toBe(4);
    expect(component.goMmtTotals.paymentPending).toBe(1500);
    expect(component.goMmtTotals.gstPending).toBe(3);
    expect(root.textContent).toContain('Go-MMT Health');
  });
});
