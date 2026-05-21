import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { InvoiceListPageComponent } from './invoice-list-page.component';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';

describe('InvoiceListPageComponent', () => {
  let fixture: ComponentFixture<InvoiceListPageComponent>;
  let component: InvoiceListPageComponent;
  let invoiceApi: { invoices: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    invoiceApi = { invoices: vi.fn() };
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

    await TestBed.configureTestingModule({
      imports: [InvoiceListPageComponent],
      providers: [
        provideRouter([]),
        { provide: CheckoutInvoiceService, useValue: invoiceApi },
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
      pageSize: 100,
      invoiceStatus: '',
    }));
  });

  it('calculates visible totals for invoice grid summaries', () => {
    expect(component.totalGrand()).toBe(13440);
    expect(component.totalBalance()).toBe(1440);
  });
});
