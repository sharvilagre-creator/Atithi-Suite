import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CheckoutInvoiceService } from './checkout-invoice.service';

describe('CheckoutInvoiceService', () => {
  let service: CheckoutInvoiceService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CheckoutInvoiceService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads departures with trimmed filters', () => {
    service.departures('hotel-1', {
      departureDate: '2026-06-04',
      balanceStatus: ' Due ',
      search: ' BK-000777 ',
      pageNumber: 1,
      pageSize: 50,
    }).subscribe(response => expect(response.items).toEqual([]));

    const request = http.expectOne(req =>
      req.url === '/api/v1/hotels/hotel-1/departures' &&
      req.params.get('departureDate') === '2026-06-04' &&
      req.params.get('balanceStatus') === 'Due' &&
      req.params.get('search') === 'BK-000777'
    );
    expect(request.request.method).toBe('GET');
    request.flush({ hotelId: 'hotel-1', departureDate: '2026-06-04', items: [], totalCount: 0, pageNumber: 1, pageSize: 50 });
  });

  it('posts invoice preview without an invoice number', () => {
    service.invoicePreview('booking-1', {
      invoiceType: 'TaxInvoice',
      billingTo: 'Guest',
      billingName: ' Asha Patel ',
      billingEmail: '',
    }).subscribe();

    const request = http.expectOne('/api/v1/bookings/booking-1/invoice-preview');
    expect(request.request.method).toBe('POST');
    expect(request.request.body.billingName).toBe('Asha Patel');
    expect(request.request.body.invoiceNumber).toBeUndefined();
    request.flush({ invoicePreview: { billingName: 'Asha Patel', currencyCode: 'INR', lines: [], taxBreakdowns: [] } });
  });

  it('confirms checkout and loads invoices through v1 routes', () => {
    service.confirmCheckout('booking-1', {
      invoiceType: 'TaxInvoice',
      billingTo: 'Guest',
      billingName: 'Asha Patel',
      roomKeysReturned: true,
      miniBarChecked: true,
      housekeepingNotified: true,
      balanceAllowed: false,
    }).subscribe();
    service.invoice('invoice-1').subscribe();
    service.invoices('hotel-1', { fromDate: '2026-06-01', toDate: '2026-06-30', search: 'INV' }).subscribe();

    const checkout = http.expectOne('/api/v1/bookings/booking-1/checkout');
    expect(checkout.request.method).toBe('POST');
    checkout.flush({ success: true, message: 'ok', data: {} });

    const detail = http.expectOne('/api/v1/invoices/invoice-1');
    expect(detail.request.method).toBe('GET');
    detail.flush({});
    const list = http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/invoices' && req.params.get('search') === 'INV');
    expect(list.request.method).toBe('GET');
    list.flush({ hotelId: 'hotel-1', items: [], totalCount: 0, pageNumber: 1, pageSize: 50 });
  });
});
