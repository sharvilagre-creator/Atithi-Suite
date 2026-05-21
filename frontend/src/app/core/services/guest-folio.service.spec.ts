import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { GuestFolioService } from './guest-folio.service';

describe('GuestFolioService', () => {
  let service: GuestFolioService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(GuestFolioService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads a booking folio from the v1 booking route', () => {
    service.folio('booking-1').subscribe();

    const request = http.expectOne('/api/v1/bookings/booking-1/folio');
    expect(request.request.method).toBe('GET');
    request.flush({});
  });

  it('posts a charge with normalized string fields', () => {
    service.postCharge('folio-1', {
      chargeTypeId: 3,
      description: ' Laundry service ',
      quantity: 2,
      unitAmount: 100,
      discountAmount: 0,
      chargeSource: 'Manual',
      folioRowVersion: 'abc',
    }).subscribe();

    const request = http.expectOne('/api/v1/folios/folio-1/charges');
    expect(request.request.method).toBe('POST');
    expect(request.request.body.description).toBe('Laundry service');
    request.flush({ success: true, message: 'ok', data: {} });
  });
});
