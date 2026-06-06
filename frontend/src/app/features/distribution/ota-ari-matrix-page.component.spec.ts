import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaAriMatrixPageComponent } from './ota-ari-matrix-page.component';

describe('OtaAriMatrixPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      connections: vi.fn(),
      ariMatrix: vi.fn(),
      createAriReconciliationRun: vi.fn(),
    } as unknown as any;
    ota.connections.mockReturnValue(
      of({ items: [{ otaConnectionId: 'connection-1', hotelId: 'hotel-1', connectionName: 'Booking sandbox' }], totalCount: 1 } as any)
    );
    ota.ariMatrix.mockReturnValue(
      of([
        {
          date: '2026-06-01',
          roomTypeName: 'Deluxe',
          pmsRoomsToSell: 4,
          lastPushedRoomsToSell: 3,
          stopSell: false,
          lastPushedStopSell: true,
          hasMismatch: true,
        },
      ] as any)
    );
    ota.createAriReconciliationRun.mockReturnValue(of({ success: true, message: 'Reconciliation queued.' } as any));

    await TestBed.configureTestingModule({
      imports: [OtaAriMatrixPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: ota }],
    }).compileComponents();
  });

  it('loads matrix rows, mismatch-only filter, row state, and manual refresh action', () => {
    const fixture = TestBed.createComponent(OtaAriMatrixPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    component.mismatchOnly = true;
    component.load();
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(ota.ariMatrix).toHaveBeenCalledWith(expect.objectContaining({ connectionId: 'connection-1', hotelId: 'hotel-1', mismatchOnly: true }));
    expect(root.textContent).toContain('Deluxe');
    expect(root.querySelector('tr.mismatch')).toBeTruthy();
    expect(root.textContent).toContain('Queue Reconciliation');
  });

  it('queues reconciliation with the current matrix filters', () => {
    const fixture = TestBed.createComponent(OtaAriMatrixPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    component.mismatchOnly = true;

    component.reconcile();

    expect(ota.createAriReconciliationRun).toHaveBeenCalledWith(
      expect.objectContaining({ connectionId: 'connection-1', hotelId: 'hotel-1', mismatchOnly: true, autoQueueFixes: false })
    );
    expect(component.message).toBe('Reconciliation queued.');
  });
});
