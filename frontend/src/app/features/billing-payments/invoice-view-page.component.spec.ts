import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { InvoiceViewPageComponent } from './invoice-view-page.component';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';

describe('InvoiceViewPageComponent', () => {
  let fixture: ComponentFixture<InvoiceViewPageComponent>;
  let component: InvoiceViewPageComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InvoiceViewPageComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ invoiceId: 'invoice-1' }) } } },
        { provide: CheckoutInvoiceService, useValue: { invoice: () => of(invoice()) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(InvoiceViewPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads and renders invoice snapshot details', () => {
    expect(component.invoice?.invoiceNumber).toBe('INV-2026-000026');
    expect(component.invoice?.lines).toHaveLength(1);
    expect(component.invoice?.taxBreakdowns).toHaveLength(1);
    expect(component.invoice?.payments).toHaveLength(1);
  });

  it('uses browser print for print and download actions', () => {
    const printSpy = vi.spyOn(window, 'print').mockImplementation(() => undefined);

    component.print();

    expect(printSpy).toHaveBeenCalled();
    printSpy.mockRestore();
  });
});

function invoice() {
  return {
    invoiceId: 'invoice-1',
    invoiceIdValue: 'invoice-1',
    invoiceNumber: 'INV-2026-000026',
    invoiceType: 'TaxInvoice',
    billingTo: 'Guest',
    billingName: 'Asha Patel',
    invoiceDateUtc: '2026-06-04T07:00:00Z',
    currencyCode: 'INR',
    subTotalAmount: 12000,
    discountAmount: 0,
    taxableAmount: 12000,
    taxAmount: 1440,
    roundOffAmount: 0,
    grandTotalAmount: 13440,
    paidAmount: 13440,
    balanceAmount: 0,
    invoiceStatus: 'Issued',
    hotelId: 'hotel-1',
    hotelName: 'Sunshine Grand',
    bookingId: 'booking-1',
    bookingNumber: 'BK-000777',
    guestName: 'Asha Patel',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    lines: [{ lineType: 'RoomCharge', serviceDate: '2026-06-01', description: 'Deluxe Room', quantity: 1, unitAmount: 12000, grossAmount: 12000, discountAmount: 0, taxPercentage: 12, taxAmount: 1440, netAmount: 13440, displayOrder: 1 }],
    taxBreakdowns: [{ taxName: 'GST 12%', taxPercentage: 12, taxableAmount: 12000, taxAmount: 1440 }],
    payments: [{ paymentId: 'payment-1', receiptNumber: 'RCT-1', paymentType: 'BalancePayment', paymentDirection: 'In', paymentMethodName: 'Cash', paymentAmount: 13440, paymentStatus: 'Success' }],
  };
}
