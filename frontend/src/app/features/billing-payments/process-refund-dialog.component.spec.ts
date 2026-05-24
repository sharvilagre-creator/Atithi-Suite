import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import type { PaymentMethodMaster } from '../../core/models/billing-promotions.model';
import type { RefundDueBooking } from '../../core/models/booking-payment.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { TranslationService } from '../../core/services/translation.service';
import { ProcessRefundDialogComponent } from './process-refund-dialog.component';

describe('ProcessRefundDialogComponent', () => {
  it('uses the gateway refund endpoint when PaymentGateway is selected', async () => {
    const { fixture, gatewayApi, bookingApi } = await setup();
    const component = fixture.componentInstance;
    component.booking = booking();
    component.paymentMethods = [gatewayMethod()];
    component.refundMethodId = 7;
    component.refundAmount = 1500;
    component.remarks = 'Cancellation refund';
    component.syncModeFromMethod();

    component.submit();

    expect(gatewayApi.createRefund).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      refundAmount: 1500,
      currencyCode: 'INR',
      refundReason: 'Cancellation refund',
    }));
    expect(bookingApi.processRefund).not.toHaveBeenCalled();
  });

  it('keeps manual refund behavior for cash refunds', async () => {
    const { fixture, gatewayApi, bookingApi } = await setup();
    const component = fixture.componentInstance;
    component.booking = booking();
    component.paymentMethods = [cashMethod()];
    component.refundMethodId = 1;
    component.refundAmount = 1000;
    component.remarks = 'Cash refund';
    component.syncModeFromMethod();

    component.submit();

    expect(bookingApi.processRefund).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      refundMethodId: 1,
      paymentMode: 'Cash',
      refundAmount: 1000,
    }));
    expect(gatewayApi.createRefund).not.toHaveBeenCalled();
  });
});

async function setup(): Promise<{
  fixture: ComponentFixture<ProcessRefundDialogComponent>;
  gatewayApi: { createRefund: ReturnType<typeof vi.fn> };
  bookingApi: { processRefund: ReturnType<typeof vi.fn> };
}> {
  TestBed.resetTestingModule();
  const gatewayApi = {
    createRefund: vi.fn(() => of({
      success: true,
      message: 'Payment gateway refund recorded.',
      data: {
        paymentGatewayRefundId: 'refund-1',
        hotelId: 'hotel-1',
        bookingId: 'booking-1',
        bookingNumber: 'BK-1',
        bookingPaymentId: 'payment-1',
        providerCode: 'RAZORPAY',
        providerName: 'Razorpay',
        gatewayPaymentId: 'pay-1',
        gatewayRefundId: 'rfnd-1',
        refundAmount: 1500,
        refundAmountInSubUnits: 150000,
        currencyCode: 'INR',
        refundStatus: 'Processing',
        requestedOnUtc: '2026-06-01T10:00:00Z',
        refundDueAmount: 0,
        paymentStatus: 'Refunded',
      },
    })),
  };
  const bookingApi = {
    processRefund: vi.fn(() => of({
      success: true,
      message: 'Refund processed.',
      data: {
        paymentId: 'payment-1',
        refundReceiptNumber: 'RCT-1',
        bookingNumber: 'BK-1',
        refundDueAmount: 0,
        paymentStatus: 'Refunded',
        rowVersion: 'rv-2',
      },
    })),
  };

  await TestBed.configureTestingModule({
    imports: [ProcessRefundDialogComponent],
    providers: [
      { provide: PaymentGatewayService, useValue: gatewayApi },
      { provide: BookingPaymentService, useValue: bookingApi },
      { provide: BillingPromotionsService, useValue: { listPaymentMethods: vi.fn(() => of({ items: [], totalCount: 0 })) } },
      { provide: TranslationService, useValue: { activeLanguage: vi.fn(() => 'en-IN'), translateOrDefault: vi.fn((_key: string, fallback: string) => fallback) } },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(ProcessRefundDialogComponent);
  fixture.detectChanges();
  return { fixture, gatewayApi, bookingApi };
}

function booking(): RefundDueBooking {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-1',
    guestName: 'Asha Rao',
    mobileNumber: '+919876543210',
    bookingStatus: 'Cancelled',
    paidAmount: 5000,
    chargeAmount: 3500,
    refundDueAmount: 1500,
    paymentStatus: 'RefundDue',
    rowVersion: 'rv-1',
  };
}

function gatewayMethod(): PaymentMethodMaster {
  return {
    id: 7,
    paymentMethodCode: 'PAYMENT_GATEWAY',
    paymentMethodName: 'Payment Gateway',
    requiresReferenceNumber: false,
    isOnline: true,
    displayOrder: 7,
    status: 'Active',
  };
}

function cashMethod(): PaymentMethodMaster {
  return {
    id: 1,
    paymentMethodCode: 'CASH',
    paymentMethodName: 'Cash',
    requiresReferenceNumber: false,
    isOnline: false,
    displayOrder: 1,
    status: 'Active',
  };
}
