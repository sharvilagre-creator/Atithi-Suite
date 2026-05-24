import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PaymentGatewayService } from './payment-gateway.service';

describe('PaymentGatewayService', () => {
  let service: PaymentGatewayService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(PaymentGatewayService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses admin gateway endpoints for sessions, events, and refunds', () => {
    service.sessions({ providerCode: 'RAZORPAY', paymentSessionStatus: 'Paid' }).subscribe();
    const sessions = http.expectOne(req =>
      req.url === '/api/v1/admin/payment-sessions' &&
      req.params.get('providerCode') === 'RAZORPAY' &&
      req.params.get('paymentSessionStatus') === 'Paid'
    );
    expect(sessions.request.method).toBe('GET');
    sessions.flush({ items: [], totalCount: 0, page: 1, pageSize: 25 });

    service.event('event-1').subscribe();
    const event = http.expectOne('/api/v1/admin/payment-gateway-events/event-1');
    expect(event.request.method).toBe('GET');
    event.flush({});

    service.createRefund('booking-1', { refundAmount: 1500, currencyCode: ' INR ', refundReason: ' Refund ' }).subscribe();
    const refund = http.expectOne('/api/v1/admin/bookings/booking-1/payment-gateway-refunds');
    expect(refund.request.method).toBe('POST');
    expect(refund.request.body.currencyCode).toBe('INR');
    expect(refund.request.body.refundReason).toBe('Refund');
    refund.flush({ success: true, message: 'ok', data: {} });
  });
});
