import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CheckoutPageComponent } from './checkout-page.component';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { GuestFolioService } from '../../core/services/guest-folio.service';

describe('CheckoutPageComponent', () => {
  let fixture: ComponentFixture<CheckoutPageComponent>;
  let component: CheckoutPageComponent;
  let checkoutApi: {
    readiness: ReturnType<typeof vi.fn>;
    invoicePreview: ReturnType<typeof vi.fn>;
    confirmCheckout: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    checkoutApi = {
      readiness: vi.fn(),
      invoicePreview: vi.fn(),
      confirmCheckout: vi.fn(),
    };
    checkoutApi.readiness.mockReturnValue(of(readiness()));
    checkoutApi.invoicePreview.mockReturnValue(of({
      bookingRowVersion: 'rv-booking-preview',
      folioRowVersion: 'rv-folio-preview',
      invoicePreview: {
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
        invoiceStatus: 'Preview',
        lines: [],
        taxBreakdowns: [],
      },
    }));
    checkoutApi.confirmCheckout.mockReturnValue(of({
      success: true,
      message: 'Checkout completed successfully.',
      data: {
        bookingId: 'booking-1',
        bookingNumber: 'BK-000777',
        bookingStatus: 'CheckedOut',
        invoiceId: 'invoice-1',
        invoiceNumber: 'INV-2026-000026',
        invoiceStatus: 'Issued',
        folioStatus: 'Closed',
        roomStatus: 'Vacant',
        housekeepingStatus: 'Dirty',
        checkedOutOnUtc: '2026-06-04T07:00:00Z',
      },
    }));

    await TestBed.configureTestingModule({
      imports: [CheckoutPageComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ bookingId: 'booking-1' }) } } },
        { provide: CheckoutInvoiceService, useValue: checkoutApi },
        { provide: GuestFolioService, useValue: { folio: () => of(folio()) } },
        { provide: BookingPaymentService, useValue: { bookingPayments: () => of({ bookingId: 'booking-1', items: [] }), summary: () => of({}), receipt: () => of({}) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CheckoutPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads readiness, folio, and payment data for the route booking', () => {
    expect(component.bookingId).toBe('booking-1');
    expect(component.readiness?.bookingNumber).toBe('BK-000777');
    expect(component.billingName).toBe('Asha Patel');
  });

  it('generates invoice preview with billing details and no invoice number', () => {
    component.generatePreview();

    expect(checkoutApi.invoicePreview).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      billingName: 'Asha Patel',
      invoiceType: 'TaxInvoice',
    }));
    expect(component.preview?.invoiceStatus).toBe('Preview');
  });

  it('wires the footer preview button to invoice preview generation', () => {
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
    const previewButton = buttons.find(button => button.textContent?.includes('Generate Invoice Preview'));

    previewButton?.click();

    expect(previewButton).toBeTruthy();
    expect(checkoutApi.invoicePreview).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      billingName: 'Asha Patel',
    }));
    expect(component.preview?.invoiceStatus).toBe('Preview');
  });

  it('closes a generated invoice preview from the preview header', () => {
    component.generatePreview();
    fixture.detectChanges();

    const dialog = fixture.nativeElement.querySelector('.invoice-preview-dialog') as HTMLElement;
    const closeButton = fixture.nativeElement.querySelector('.preview-close') as HTMLButtonElement;
    closeButton.click();

    expect(dialog.getAttribute('role')).toBe('dialog');
    expect(component.preview).toBeTruthy();
    expect(component.previewOpen).toBe(false);
  });

  it('enables checkout after invoice preview without requiring optional operational audit checks', () => {
    component.generatePreview();
    fixture.detectChanges();

    component.roomKeysReturned = false;
    component.miniBarChecked = false;
    component.housekeepingNotified = true;

    const footerConfirm = fixture.nativeElement.querySelector('.checkout-action-bar .confirm') as HTMLButtonElement;
    const previewConfirm = fixture.nativeElement.querySelector('.invoice-preview-footer .confirm') as HTMLButtonElement;

    expect(component.canConfirm(component.readiness!)).toBe(true);
    expect(footerConfirm.disabled).toBe(false);
    expect(previewConfirm.disabled).toBe(false);
  });

  it('confirms checkout from the invoice preview dialog', () => {
    component.generatePreview();
    fixture.detectChanges();

    const previewConfirm = fixture.nativeElement.querySelector('.invoice-preview-footer .confirm') as HTMLButtonElement;
    previewConfirm.click();

    expect(checkoutApi.confirmCheckout).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      bookingRowVersion: 'rv-booking-preview',
      folioRowVersion: 'rv-folio-preview',
      roomKeysReturned: false,
      miniBarChecked: false,
      housekeepingNotified: true,
    }));
  });

  it('passes row versions and confirmation fields to confirm checkout', () => {
    component.roomKeysReturned = true;
    component.miniBarChecked = true;
    component.housekeepingNotified = true;
    component.preview = {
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
      invoiceStatus: 'Preview',
      lines: [],
      taxBreakdowns: [],
    };

    component.confirmCheckout();

    expect(checkoutApi.confirmCheckout).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      bookingRowVersion: 'rv-booking',
      folioRowVersion: 'rv-folio',
      roomKeysReturned: true,
      miniBarChecked: true,
    }));
    expect(component.completed?.invoiceNumber).toBe('INV-2026-000026');
  });

  it('surfaces preview validation errors', () => {
    checkoutApi.invoicePreview.mockReturnValue(throwError(() => ({ error: { errors: { billingName: ['Billing name is required.'] } } })));

    component.generatePreview();

    expect(component.errorMessage).toBe('Billing name is required.');
    expect(component.actionLoading).toBe(false);
  });
});

function readiness() {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-000777',
    canCheckout: true,
    bookingRowVersion: 'rv-booking',
    folioRowVersion: 'rv-folio',
    issues: [],
    warnings: [],
    checklist: [{ code: 'BOOKING_CHECKED_IN', label: 'Booking is checked in', status: 'Passed' }],
    summary: {
      folioId: 'folio-1',
      folioNumber: 'FOL-0001',
      folioStatus: 'Open',
      currencyCode: 'INR',
      roomCharges: 10000,
      extraCharges: 2000,
      taxAmount: 1440,
      discountAmount: 0,
      totalCharges: 13440,
      paidAmount: 13440,
      balanceAmount: 0,
      bookingStatus: 'CheckedIn',
      paymentStatus: 'Paid',
      roomNumbers: '101',
      roomTypeNames: 'Deluxe',
      checkInDate: '2026-06-01',
      checkoutDate: '2026-06-04',
    },
  };
}

function folio() {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-000777',
    folioId: 'folio-1',
    folioNumber: 'FOL-0001',
    folioStatus: 'Open',
    hotelId: 'hotel-1',
    hotelName: 'Sunshine Grand',
    guestName: 'Asha Patel',
    mobileNumber: '+91-9876543210',
    roomNumber: '101',
    roomTypeName: 'Deluxe',
    checkInDate: '2026-06-01',
    checkoutDate: '2026-06-04',
    bookingStatus: 'CheckedIn',
    paymentStatus: 'Paid',
    currencyCode: 'INR',
    rowVersion: 'rv-folio',
    summary: { roomCharges: 10000, extraCharges: 2000, taxAmount: 1440, discountAmount: 0, totalCharges: 13440, payments: 13440, balance: 0 },
    roomCharges: [],
    charges: [],
    payments: [],
  };
}
