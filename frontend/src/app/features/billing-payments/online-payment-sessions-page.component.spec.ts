import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import type { PaymentSession } from '../../core/models/payment-gateway.model';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { OnlinePaymentSessionsPageComponent } from './online-payment-sessions-page.component';

describe('OnlinePaymentSessionsPageComponent', () => {
  it('loads payment sessions and reconciles a selected session', async () => {
    const session = paymentSession();
    const api = {
      sessions: vi.fn(() => of({ items: [session], totalCount: 1, page: 1, pageSize: 10 })),
      reconcile: vi.fn(() => of({ paymentSessionId: session.paymentSessionId, status: 'Paid', message: 'Payment session reconciled as paid.' })),
    };
    const { fixture } = await setup(api);

    const text = fixture.nativeElement.textContent as string;
    expect(api.sessions).toHaveBeenCalledWith(expect.objectContaining({ page: 1, pageSize: 10 }));
    expect(text).toContain('PS-1001');
    expect(text).toContain('BK-1001');
    expect(text).toContain('Razorpay');

    fixture.componentInstance.reconcile(session);
    fixture.detectChanges();

    expect(api.reconcile).toHaveBeenCalledWith('session-1');
    expect(fixture.nativeElement.textContent).toContain('Payment session reconciled as paid.');
  });

  it('applies filters when searching', async () => {
    const api = {
      sessions: vi.fn(() => of({ items: [], totalCount: 0, page: 1, pageSize: 10 })),
      reconcile: vi.fn(),
    };
    const { fixture } = await setup(api);

    fixture.componentInstance.filters.bookingNumber = 'BK-1001';
    fixture.componentInstance.filters.paymentSessionStatus = 'Paid';
    fixture.componentInstance.search();

    expect(api.sessions).toHaveBeenLastCalledWith(expect.objectContaining({
      bookingNumber: 'BK-1001',
      paymentSessionStatus: 'Paid',
      page: 1,
    }));
  });
});

async function setup(api: Partial<PaymentGatewayService>): Promise<{ fixture: ComponentFixture<OnlinePaymentSessionsPageComponent> }> {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [OnlinePaymentSessionsPageComponent],
    providers: [{ provide: PaymentGatewayService, useValue: api }],
  }).compileComponents();

  const fixture = TestBed.createComponent(OnlinePaymentSessionsPageComponent);
  fixture.detectChanges();
  return { fixture };
}

function paymentSession(): PaymentSession {
  return {
    paymentSessionId: 'session-1',
    hotelId: 'hotel-1',
    bookingId: 'booking-1',
    bookingNumber: 'BK-1001',
    providerCode: 'RAZORPAY',
    providerName: 'Razorpay',
    sessionNumber: 'PS-1001',
    gatewayOrderId: 'order_test_1',
    gatewayPaymentId: 'pay_test_1',
    amount: 2000,
    amountInSubUnits: 200000,
    currencyCode: 'INR',
    paymentPurpose: 'BookingPayment',
    paymentSessionStatus: 'Paid',
    customerName: 'Raj Patel',
    initiatedOnUtc: '2026-06-01T10:00:00Z',
    expiresOnUtc: '2026-06-01T10:15:00Z',
  };
}
