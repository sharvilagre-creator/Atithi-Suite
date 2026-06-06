import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { GoMmtPaymentSettlementPageComponent } from './go-mmt-payment-settlement-page.component';

describe('GoMmtPaymentSettlementPageComponent', () => {
  let service: any;

  beforeEach(async () => {
    service = {
      goMmtSettlements: vi.fn(),
      reconcileGoMmtSettlement: vi.fn(),
    };
    service.goMmtSettlements.mockReturnValue(
      of({
        totalCount: 1,
        items: [
          {
            settlementRecordId: 'settlement-1',
            hotelId: 'hotel-1',
            otaConnectionId: 'go-mmt-1',
            otaChannelId: 4,
            brandCode: 'MAKEMYTRIP',
            bookingId: 'booking-1',
            externalReservationId: 'MMT-1',
            paymentCollectType: 'OtaCollect',
            grossAmount: 2000,
            commissionAmount: 200,
            tdsAmount: 20,
            gstOnCommissionAmount: 36,
            netSettlementAmount: 1744,
            settlementStatus: 'Pending',
            bankReferenceNumber: 'UTR1',
            settlementDate: '2026-06-02',
            rowVersion: 'rv-settlement',
          },
        ],
      } as any)
    );
    service.reconcileGoMmtSettlement.mockReturnValue(of({ success: true, message: 'Settlement updated.' } as any));

    await TestBed.configureTestingModule({
      imports: [GoMmtPaymentSettlementPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: service }],
    }).compileComponents();
  });

  it('loads settlement filters and reconciles a row with row version', () => {
    const fixture = TestBed.createComponent(GoMmtPaymentSettlementPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.status = 'Pending';
    component.search = 'MMT-1';
    component.load();
    component.reconcile(component.rows[0], 'MarkReconciled');

    expect(service.goMmtSettlements).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Pending', search: 'MMT-1', pageSize: 100 })
    );
    expect(service.reconcileGoMmtSettlement).toHaveBeenCalledWith(
      'settlement-1',
      expect.objectContaining({
        action: 'MarkReconciled',
        settledAmount: 1744,
        bankReferenceNumber: 'UTR1',
        rowVersion: 'rv-settlement',
      })
    );
    expect(component.message).toBe('Settlement updated.');
  });
});
