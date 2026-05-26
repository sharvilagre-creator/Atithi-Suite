import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { InvoiceListPageComponent } from './invoice-list-page.component';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { HotelBookingPolicySettingsService } from '../../core/services/hotel-booking-policy-settings.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';

describe('InvoiceListPageComponent', () => {
  let fixture: ComponentFixture<InvoiceListPageComponent>;
  let component: InvoiceListPageComponent;
  let invoiceApi: { invoices: ReturnType<typeof vi.fn>; invoice: ReturnType<typeof vi.fn> };
  let policyApi: { listSettings: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    invoiceApi = { invoices: vi.fn(), invoice: vi.fn() };
    policyApi = { listSettings: vi.fn() };
    invoiceApi.invoices.mockReturnValue(of({
      hotelId: 'hotel-1',
      totalCount: 1,
      pageNumber: 1,
      pageSize: 100,
      items: [{
        invoiceId: 'invoice-1',
        invoiceNumber: 'INV-2026-000026',
        bookingId: 'booking-1',
        bookingNumber: 'BK-000777',
        guestName: 'Asha Patel',
        billingName: 'Asha Patel',
        invoiceDateUtc: '2026-06-04T07:00:00Z',
        billingTo: 'Guest',
        currencyCode: 'INR',
        grandTotalAmount: 13440,
        paidAmount: 12000,
        balanceAmount: 1440,
        invoiceStatus: 'Issued',
      }],
    }));
    invoiceApi.invoice.mockReturnValue(of(invoiceDetail()));
    policyApi.listSettings.mockReturnValue(of({
      items: [bookingPolicy()],
      totalCount: 1,
      page: 1,
      pageSize: 1,
    }));

    await TestBed.configureTestingModule({
      imports: [InvoiceListPageComponent],
      providers: [
        provideRouter([]),
        { provide: CheckoutInvoiceService, useValue: invoiceApi },
        { provide: HotelBookingPolicySettingsService, useValue: policyApi },
        { provide: RateInventoryService, useValue: { listHotels: () => of([{ id: 'hotel-1', name: 'Sunshine Grand' }]) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(InvoiceListPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads invoice rows for the selected hotel and filters', () => {
    expect(component.rows).toHaveLength(1);
    expect(invoiceApi.invoices).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      pageNumber: 1,
      pageSize: 20,
      invoiceStatus: '',
    }));
  });

  it('calculates visible totals for invoice grid summaries', () => {
    expect(component.totalGrand()).toBe(13440);
    expect(component.totalBalance()).toBe(1440);
  });

  it('reloads invoices when the pager changes page', () => {
    component.changePage({ pageIndex: 1, pageSize: 50 });

    expect(component.page).toBe(2);
    expect(component.pageSize).toBe(50);
    expect(invoiceApi.invoices).toHaveBeenLastCalledWith('hotel-1', expect.objectContaining({
      pageNumber: 2,
      pageSize: 50,
    }));
  });

  it('sorts visible invoice rows by the selected header', () => {
    component.rows = [
      {
        invoiceId: 'invoice-2',
        invoiceNumber: 'INV-2026-000002',
        bookingId: 'booking-2',
        bookingNumber: 'BK-000002',
        guestName: 'Zara Shah',
        billingName: 'Zara Shah',
        invoiceDateUtc: '2026-06-05T07:00:00Z',
        billingTo: 'Guest',
        currencyCode: 'INR',
        grandTotalAmount: 6000,
        paidAmount: 6000,
        balanceAmount: 0,
        invoiceStatus: 'Paid',
      },
      {
        invoiceId: 'invoice-1',
        invoiceNumber: 'INV-2026-000001',
        bookingId: 'booking-1',
        bookingNumber: 'BK-000001',
        guestName: 'Asha Patel',
        billingName: 'Asha Patel',
        invoiceDateUtc: '2026-06-04T07:00:00Z',
        billingTo: 'Guest',
        currencyCode: 'INR',
        grandTotalAmount: 8000,
        paidAmount: 5000,
        balanceAmount: 3000,
        invoiceStatus: 'Issued',
      },
    ];

    component.sortBy('billingName');
    expect(component.sortedRows().map(row => row.billingName)).toEqual(['Asha Patel', 'Zara Shah']);

    component.sortBy('billingName');
    expect(component.sortedRows().map(row => row.billingName)).toEqual(['Zara Shah', 'Asha Patel']);
  });

  it('opens invoice detail in the list preview instead of navigating away', () => {
    component.openInvoice(component.rows[0], 'view');

    expect(invoiceApi.invoice).toHaveBeenCalledWith('invoice-1');
    expect(component.selectedInvoice?.invoiceNumber).toBe('INV-2026-000026');
    expect(policyApi.listSettings).toHaveBeenCalledWith(expect.objectContaining({ hotelId: 'hotel-1', status: 'Active' }));
    expect(component.invoicePreviewLoading).toBe(false);
  });

  it('shows hotel terms from booking policy settings on invoice preview', () => {
    component.openInvoice(component.rows[0], 'view');

    expect(component.selectedInvoicePolicyText).toBe('Checkout time is 11 AM.');
  });

  it('clears the in-page invoice preview', () => {
    component.openInvoice(component.rows[0], 'view');

    component.closeInvoicePreview();

    expect(component.selectedInvoice).toBeNull();
    expect(component.invoicePreviewTitle).toBe('');
  });
});

function invoiceDetail() {
  return {
    invoiceId: 'invoice-1',
    invoiceIdValue: 'invoice-1',
    invoiceNumber: 'INV-2026-000026',
    invoiceType: 'TaxInvoice',
    hotelId: 'hotel-1',
    hotelName: 'Sunshine Grand',
    hotelAddress: 'MG Road',
    hotelTaxNumber: '27ABCDE1234F1Z5',
    bookingId: 'booking-1',
    bookingNumber: 'BK-000777',
    guestName: 'Asha Patel',
    mobileNumber: '9000000000',
    roomNumbers: '101',
    checkInDate: '2026-06-01T00:00:00Z',
    checkoutDate: '2026-06-04T00:00:00Z',
    billingTo: 'Guest',
    billingName: 'Asha Patel',
    billingEmail: 'asha@example.com',
    billingPhone: '9000000000',
    billingAddress: 'Pune',
    taxRegistrationNumber: '',
    placeOfSupply: 'Maharashtra',
    invoiceDateUtc: '2026-06-04T07:00:00Z',
    currencyCode: 'INR',
    subTotalAmount: 12000,
    discountAmount: 0,
    taxableAmount: 12000,
    taxAmount: 1440,
    roundOffAmount: 0,
    grandTotalAmount: 13440,
    paidAmount: 12000,
    balanceAmount: 1440,
    invoiceStatus: 'Issued',
    notes: '',
    footerText: '',
    lines: [{
      id: 'line-1',
      lineType: 'Room',
      serviceDate: '2026-06-01T00:00:00Z',
      description: 'Room charge',
      quantity: 3,
      unitAmount: 4000,
      grossAmount: 12000,
      discountAmount: 0,
      taxProfileId: 1,
      taxPercentage: 12,
      taxAmount: 1440,
      netAmount: 13440,
      displayOrder: 1,
    }],
    taxBreakdowns: [{
      taxProfileId: 1,
      taxName: 'GST',
      taxPercentage: 12,
      taxableAmount: 12000,
      taxAmount: 1440,
    }],
    payments: [{
      paymentId: 'payment-1',
      receiptNumber: 'REC-1',
      paymentType: 'Payment',
      paymentDirection: 'In',
      paymentMethodName: 'Cash',
      paymentAmount: 12000,
      paymentStatus: 'Completed',
      paidOnUtc: '2026-06-04T07:30:00Z',
      transactionReference: '',
    }],
  };
}

function bookingPolicy() {
  return {
    id: 'policy-1',
    hotelId: 'hotel-1',
    hotelCode: 'SUN',
    hotelName: 'Sunshine Grand',
    idProofRequired: true,
    idProofRequiredAt: 'CheckIn',
    minimumGuestAge: 18,
    childrenAllowed: true,
    childAgeLimit: 12,
    petsAllowed: false,
    smokingAllowed: false,
    unmarriedCouplesAllowed: true,
    localIdAllowed: true,
    defaultCancellationPolicyId: null,
    defaultCancellationPolicyName: null,
    defaultNoShowPolicyId: null,
    defaultNoShowPolicyName: null,
    termsAndConditions: 'Checkout time is 11 AM.',
    privacyPolicyText: null,
    status: 'Active',
  };
}
