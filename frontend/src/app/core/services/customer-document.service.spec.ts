import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CustomerDocumentService } from './customer-document.service';

describe('CustomerDocumentService', () => {
  let service: CustomerDocumentService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CustomerDocumentService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses customer-owned document routes', () => {
    service.voucher('booking-1').subscribe();
    const voucher = http.expectOne('/api/v1/customer/bookings/booking-1/voucher');
    expect(voucher.request.method).toBe('GET');
    voucher.flush({});

    service.invoices('booking-1').subscribe();
    const invoices = http.expectOne('/api/v1/customer/bookings/booking-1/invoices');
    expect(invoices.request.method).toBe('GET');
    invoices.flush([]);

    service.invoiceDownload('invoice-1').subscribe();
    const invoice = http.expectOne('/api/v1/customer/invoices/invoice-1/download');
    expect(invoice.request.method).toBe('GET');
    invoice.flush({});

    service.receiptDownload('payment-1').subscribe();
    const receipt = http.expectOne('/api/v1/customer/payments/payment-1/receipt/download');
    expect(receipt.request.method).toBe('GET');
    receipt.flush({});
  });

  it('uploads id proof as multipart form data', () => {
    const file = new File(['content'], 'passport.pdf', { type: 'application/pdf' });

    service.uploadIdProof('booking-1', {
      documentTypeId: 2,
      documentNumber: ' P1234567 ',
      issuingCountry: ' IN ',
      file,
    }).subscribe();

    const request = http.expectOne('/api/v1/customer/bookings/booking-1/id-proof');
    expect(request.request.method).toBe('POST');
    expect(request.request.body instanceof FormData).toBe(true);
    expect(request.request.body.get('documentNumber')).toBe('P1234567');
    expect(request.request.body.get('issuingCountry')).toBe('IN');
    request.flush({});
  });
});
