import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { GoMmtHealthPageComponent } from './go-mmt-health-page.component';

describe('GoMmtHealthPageComponent', () => {
  let fixture: ComponentFixture<GoMmtHealthPageComponent>;
  let service: { goMmtHealth: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      goMmtHealth: vi.fn(() =>
        of({
          totalCount: 1,
          items: [
            {
              connectionId: 'go-mmt-1',
              hotelId: 'hotel-1',
              connectionStatus: 'Active',
              makeMyTripEnabled: true,
              goibiboEnabled: false,
              ariPending: 2,
              ariFailed: 1,
              bookingsToday: 3,
              makeMyTripBookingsToday: 2,
              goibiboBookingsToday: 1,
              paymentPendingAmount: 1250,
              gstInvoicePending: 4,
              needsReview: 5,
              latestErrorCode: 'GO_MMT_TOKEN_INVALID',
            },
          ],
        })
      ),
    };

    await TestBed.configureTestingModule({
      imports: [GoMmtHealthPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: service }, provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(GoMmtHealthPageComponent);
    fixture.detectChanges();
  });

  it('loads Go-MMT health rows, totals, and action links', () => {
    const component = fixture.componentInstance;
    const root: HTMLElement = fixture.nativeElement;

    expect(service.goMmtHealth).toHaveBeenCalledWith({ pageSize: 100 });
    expect(component.rows.length).toBe(1);
    expect(component.totals.ariFailed).toBe(1);
    expect(component.totals.paymentPending).toBe(1250);
    expect(component.totals.gstPending).toBe(4);
    expect(component.totals.needsReview).toBe(5);
    expect(root.textContent).toContain('GO_MMT_TOKEN_INVALID');
    expect(root.textContent).toContain('GST Invoices');
  });
});
