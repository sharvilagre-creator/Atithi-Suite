import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaModificationsPageComponent } from './ota-modifications-page.component';

describe('OtaModificationsPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      modifications: vi.fn(),
    };
    ota.modifications.mockReturnValue(
      of({
        items: [
          {
            otaModificationReviewId: 'review-1',
            externalReservationId: 'res-1',
            bookingNumber: 'BK-1',
            guestName: 'Ada Lovelace',
            checkInDate: '2026-06-01',
            checkoutDate: '2026-06-03',
            modificationType: 'StayDates',
            riskLevel: 'High',
            reviewStatus: 'NeedsReview',
          },
        ],
        totalCount: 1,
      } as any)
    );

    await TestBed.configureTestingModule({
      imports: [OtaModificationsPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: ota }, provideRouter([])],
    }).compileComponents();
  });

  it('loads filters, risk/status badges, and action links', () => {
    const fixture = TestBed.createComponent(OtaModificationsPageComponent);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(ota.modifications).toHaveBeenCalledWith(expect.objectContaining({ reviewStatus: 'NeedsReview', pageSize: 50 }));
    expect(root.textContent).toContain('res-1');
    expect(root.textContent).toContain('Ada Lovelace');
    expect(root.textContent).toContain('High');
    expect(root.querySelector('.ota-badge.warn')).toBeTruthy();
    expect(root.querySelector('a.ota-row-button')?.textContent).toContain('Open');
  });

  it('filters and displays Go-MMT payment, GST, and corporate fields', () => {
    ota.modifications.mockReturnValueOnce(
      of({
        items: [
          {
            otaModificationReviewId: 'mmt-review',
            externalReservationId: 'MMT-MOD-1',
            otaChannelName: 'MakeMyTrip / Goibibo',
            channelCode: 'GO_MMT',
            guestName: 'Grace Hopper',
            checkInDate: '2026-06-10',
            checkoutDate: '2026-06-12',
            modificationType: 'Mixed',
            riskLevel: 'High',
            reviewStatus: 'NeedsReview',
            goMmtPaymentStatus: 'Paid',
            goMmtInvoiceStatus: 'Pending',
            isMyBizBooking: true,
          },
          {
            otaModificationReviewId: 'expedia-review',
            externalReservationId: 'EXP-MOD-1',
            otaChannelName: 'Expedia',
            channelCode: 'EXPEDIA',
            guestName: 'Ada Lovelace',
            modificationType: 'Payment',
            riskLevel: 'Critical',
            reviewStatus: 'NeedsReview',
            expediaBusinessModel: 'ExpediaCollect',
          },
        ],
        totalCount: 2,
      } as any)
    );
    const fixture = TestBed.createComponent(OtaModificationsPageComponent);
    fixture.componentInstance.channelFilter = 'GO_MMT';
    fixture.componentInstance.paymentFilter = 'Paid';
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.textContent).toContain('MMT-MOD-1');
    expect(root.textContent).toContain('Paid');
    expect(root.textContent).toContain('Pending');
    expect(root.textContent).toContain('MyBiz');
    expect(root.textContent).not.toContain('EXP-MOD-1');
  });

  it('shows empty, loading, and error states without shifting the table surface', () => {
    ota.modifications.mockReturnValueOnce(of({ items: [], totalCount: 0 } as any));
    const fixture = TestBed.createComponent(OtaModificationsPageComponent);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No OTA modification reviews found.');

    ota.modifications.mockReturnValueOnce(throwError(() => new Error('failed')));
    fixture.componentInstance.load();
    fixture.detectChanges();
    expect(fixture.componentInstance.rows).toEqual([]);
    expect(fixture.componentInstance.loading).toBe(false);
  });
});
