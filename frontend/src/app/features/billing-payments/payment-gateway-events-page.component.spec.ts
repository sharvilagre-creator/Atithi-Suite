import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { PaymentGatewayEvent } from '../../core/models/payment-gateway.model';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { PaymentGatewayEventsPageComponent } from './payment-gateway-events-page.component';

describe('PaymentGatewayEventsPageComponent', () => {
  it('loads gateway events and fetches payload detail on view', async () => {
    const row = gatewayEvent({ rawPayload: null, headersJson: null });
    const detail = gatewayEvent({ rawPayload: '{"event":"payment.captured"}', headersJson: '{"signature":"sig"}' });
    const api = {
      events: vi.fn(() => of({ items: [row], totalCount: 1, page: 1, pageSize: 50 })),
      event: vi.fn(() => of(detail)),
    };
    const { fixture } = await setup(api);

    const text = fixture.nativeElement.textContent as string;
    expect(api.events).toHaveBeenCalledWith(expect.objectContaining({ page: 1, pageSize: 10 }));
    expect(text).toContain('payment.captured');
    expect(text).toContain('Verified');

    fixture.componentInstance.view(row);
    fixture.detectChanges();

    expect(api.event).toHaveBeenCalledWith('event-1');
    expect(fixture.nativeElement.textContent).toContain('"event": "payment.captured"');
  });

  it('uses current filters when searching event logs', async () => {
    const api = {
      events: vi.fn(() => of({ items: [], totalCount: 0, page: 1, pageSize: 50 })),
      event: vi.fn(),
    };
    const { fixture } = await setup(api);

    fixture.componentInstance.filters.providerCode = 'RAZORPAY';
    fixture.componentInstance.filters.processingStatus = 'Failed';
    fixture.componentInstance.search();

    expect(api.events).toHaveBeenLastCalledWith(expect.objectContaining({
      providerCode: 'RAZORPAY',
      processingStatus: 'Failed',
      page: 1,
      pageSize: 10,
    }));
  });
});

async function setup(api: Partial<PaymentGatewayService>): Promise<{ fixture: ComponentFixture<PaymentGatewayEventsPageComponent> }> {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [PaymentGatewayEventsPageComponent],
    providers: [{ provide: PaymentGatewayService, useValue: api }, provideRouter([])],
  }).compileComponents();

  const fixture = TestBed.createComponent(PaymentGatewayEventsPageComponent);
  fixture.detectChanges();
  return { fixture };
}

function gatewayEvent(overrides: Partial<PaymentGatewayEvent> = {}): PaymentGatewayEvent {
  return {
    paymentGatewayEventId: 'event-1',
    hotelId: 'hotel-1',
    providerCode: 'RAZORPAY',
    providerName: 'Razorpay',
    eventId: 'evt_1',
    eventType: 'payment.captured',
    gatewayOrderId: 'order_test_1',
    gatewayPaymentId: 'pay_test_1',
    paymentSessionId: 'session-1',
    bookingId: 'booking-1',
    bookingNumber: 'BK-1001',
    rawPayload: null,
    headersJson: null,
    isSignatureVerified: true,
    processingStatus: 'Processed',
    receivedOnUtc: '2026-06-01T10:00:00Z',
    ...overrides,
  };
}
